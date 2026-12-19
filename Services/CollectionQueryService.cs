namespace CollectionService.Services;
using CollectionService.Models;
using CollectionService.DTOs;

public class CollectionQueryService
{
    private readonly CollectionStore _collectionStore;
    private readonly IUserAccessClient _userAccessClient;
    private readonly ICatalogServiceClient _catalogServiceClient;
    public CollectionQueryService(CollectionStore collectionStore,
        IUserAccessClient userAccessClient,
        ICatalogServiceClient catalogServiceClient)
    {
        _collectionStore = collectionStore;
        _userAccessClient = userAccessClient;
        _catalogServiceClient = catalogServiceClient;
    }
    public async Task<Collection> CreateCollectionAsync(CreateCollectionDto collectionDto, Guid ownerId)
    {
        var collection = new Collection
        {
            Name = collectionDto.Name.Trim(),
            Description = collectionDto.Description?.Trim(),
            CreatedAt = DateTime.UtcNow,
            Visibility = collectionDto.Visibility,
            OwnerId = ownerId
        };
        return await _collectionStore.CreateCollectionAsync(collection);
    }

    public async Task<List<CollectionPreviewDto>> GetUserCollectionsAsync(Guid ownerId,
        string? accessToken)
    {
        var collections = await _collectionStore.GetUserCollectionsAsync(ownerId);
        var response = new List<CollectionPreviewDto>();
        if (collections.Count == 0)
        {
            return new List<CollectionPreviewDto>();
        }
        var chunks = collections.Chunk(100);
        foreach (var chunk in chunks)
        {
            
            var request = new UserAccessCheckRequestDto
            {
                AccessToken = accessToken,
                Checks = chunk.Select(c => new UserAccessCheckItemDto
                {
                    OwnerId = c.OwnerId,
                    Section = "collection",
                    Visibility = c.Visibility.ToString().ToLowerInvariant()
                }).ToList()
            };
            var accessResponse = await _userAccessClient.CheckUserAccessAsync(request);
            if (accessResponse.Items.Count != chunk.Length)
            {
                throw new InvalidOperationException(
                    "Количество результатов проверки доступа не совпадает с количеством запросов"
                );
            }
            var allowedCollectionIds = chunk
                .Zip(accessResponse.Items)
                .Where(pair => pair.Second.Allowed)
                .Select(pair => pair.First.Id)
                .ToHashSet();
            response.AddRange(
                chunk
                    .Where(c => allowedCollectionIds.Contains(c.Id))
                    .Select(c => new CollectionPreviewDto
                    {
                        Id = c.Id,
                        Name = c.Name
                    })
            );
        }
        return response;
    }

    public async Task<CollectionDto> GetCollectionByIdAsync(
        int collectionId,
        string? accessToken
    )
    {
        var collection = await _collectionStore.GetCollectionByIdAsync(collectionId);

        if (collection == null)
        {
            throw new KeyNotFoundException(
                $"Коллекция с ID {collectionId} не найдена"
            );
        }

        var request = new UserAccessCheckRequestDto
        {
            AccessToken = accessToken,
            Checks = new List<UserAccessCheckItemDto>
            {
                new UserAccessCheckItemDto
                {
                    OwnerId = collection.OwnerId,
                    Section = "collection",
                    Visibility = collection.Visibility.ToString().ToLowerInvariant()
                }
            }
        };

        var accessResponse = await _userAccessClient.CheckUserAccessAsync(request);

        if (accessResponse.Items.Count != 1)
        {
            throw new InvalidOperationException(
                "Количество результатов проверки доступа не совпадает с количеством запросов"
            );
        }

        var accessResult = accessResponse.Items[0];

        if (!accessResult.Allowed)
        {
            throw new UnauthorizedAccessException(
                $"Доступ к коллекции с ID {collectionId} запрещен"
            );
        }

        var collectionItems = await _collectionStore
            .GetCollectionItemsByCollectionIdAsync(collectionId);

        if (collectionItems.Count == 0)
        {
            return new CollectionDto
            {
                Id = collection.Id,
                Name = collection.Name,
                Items = new List<ResolvedCatalogObjectDto>()
            };
        }

        var objectIds = collectionItems
            .Select(i => i.ObjectId)
            .ToList();

        var catalogRequest = new ResolveCatalogObjectsRequestDto
        {
            ObjectIds = objectIds
        };

        var catalogResponse = await _catalogServiceClient
            .ResolveCatalogObjectsAsync(catalogRequest);

        var catalogObjectsById = catalogResponse.Items
            .ToDictionary(x => x.Id);

        var ratingSummaries = await _collectionStore
            .RatingSummariesAsync(objectIds);
        
        var ratingsByObjectId = ratingSummaries
            .ToDictionary(x => x.ObjectId);

        return new CollectionDto
        {
            Id = collection.Id,
            Name = collection.Name,
            Items = collectionItems
                .Where(i => catalogObjectsById.ContainsKey(i.ObjectId))
                .Select(i =>
                {
                    var catalogObject = catalogObjectsById[i.ObjectId];

                    var ratingSummary = ratingsByObjectId.TryGetValue(
                        i.ObjectId,
                        out var rating
                    )
                        ? new RatingDto
                        {
                            Average = rating.Average,
                            Count = rating.Count
                        }
                        : new RatingDto
                        {
                            Average = null,
                            Count = 0
                        };

                    return new ResolvedCatalogObjectDto
                    {
                        Id = catalogObject.Id,
                        Title = catalogObject.Title,
                        CategoryId = catalogObject.CategoryId,
                        ImageUrl = catalogObject.ImageUrl,
                        Capabilities = catalogObject.Capabilities,
                        RatingSummary = ratingSummary
                    };
                })
                .ToList()
        };
    }

    public async Task<GetRatingSummariesResponseDto> GetRatingSummariesAsync(
        List<int> objectIds)
    {
        var uniqueObjectIds = objectIds.Distinct().ToList();
        var summaries = await _collectionStore.RatingSummariesAsync(uniqueObjectIds);
        var summariesByObjectId = summaries.ToDictionary(s => s.ObjectId);
        var result = new GetRatingSummariesResponseDto
        {
            Items = new List<RatingSummaryItemDto>()
        };
        foreach (var objectId in uniqueObjectIds)
        {
            if (summariesByObjectId.TryGetValue(objectId, out var summary))
            {
                result.Items.Add(new RatingSummaryItemDto
                {
                    ObjectId = objectId,
                    RatingSummary = new RatingDto
                    {
                        Average = summary.Average,
                        Count = summary.Count
                    }
                });
            }
            else
            {
                result.Items.Add(new RatingSummaryItemDto
                {
                    ObjectId = objectId,
                    RatingSummary = new RatingDto
                    {
                        Average = null,
                        Count = 0
                    }
                });
            }
        }
        return result;
    }

    public async Task<CollectionItemDto> AddCollectionItemAsync(
        int collectionId,
        CreateCollectionItemDto collectionItemDto,
        Guid ownerId
    )
    {
        var collection = await _collectionStore.GetCollectionByIdAsync(collectionId);
        if (collection == null)
        {
            throw new KeyNotFoundException($"Коллекция с ID {collectionId} не найдена");
        }
        if (collection.OwnerId != ownerId)
        {
            throw new UnauthorizedAccessException(
                "Добавлять объекты может только владелец коллекции"
            );
        }
        var itemExists = await _collectionStore.CollectionItemExistsAsync(
            collectionId,
            collectionItemDto.ObjectId
        );

        if (itemExists)
        {
            throw new InvalidOperationException(
                "Этот объект уже добавлен в коллекцию"
            );
        }
        var collectionItem = new CollectionItem
        {
            CollectionId = collectionId,
            ObjectId = collectionItemDto.ObjectId
        };
        var catalogResponse = await _catalogServiceClient.ResolveCatalogObjectsAsync(
            new ResolveCatalogObjectsRequestDto
            {
                ObjectIds = new List<int> { collectionItemDto.ObjectId }
            }
        );
        var catalogObject = catalogResponse.Items.FirstOrDefault();
        if (catalogObject == null)
        {
            throw new KeyNotFoundException(
                $"Объект с ID {collectionItemDto.ObjectId} не найден в каталоге"
            );
        }
        var result = await _collectionStore.CreateCollectionItemAsync(collectionItem);
        Console.WriteLine($"Saved item ID: {result.Id}");
        Console.WriteLine($"Saved Collection ID: {result.CollectionId}");
        Console.WriteLine($"Saved Object ID: {result.ObjectId}");
        var response = new CollectionItemDto
        {
            Id = result.Id,
            ObjectId = result.ObjectId,
            Object = catalogObject,
            ObjectStatus = "available"
        };
        return response;
    }

    public async Task<CollectionDto> UpdateCollectionAsync(
        int collectionId, 
        UpdateCollectionDto updateDto, 
        Guid ownerId
    )
    {
        var collection = await _collectionStore.GetCollectionByIdAsync(collectionId);
        if (collection == null)
        {
            throw new KeyNotFoundException($"Коллекция с ID {collectionId} не найдена");
        }
        if (collection.OwnerId != ownerId)
        {
            throw new UnauthorizedAccessException(
                "Обновлять коллекцию может только владелец"
            );
        }
        collection.Name = updateDto.Name?.Trim() ?? collection.Name;
        collection.Description = updateDto.Description?.Trim() ?? collection.Description;
        collection.Visibility = updateDto.Visibility ?? collection.Visibility;
        var updatedCollection = await _collectionStore.UpdateCollectionAsync(collection);
        return new CollectionDto
        {
            Id = updatedCollection.Id,
            Name = updatedCollection.Name,
            Items = new List<ResolvedCatalogObjectDto>()
        };
    }

    public async Task DeleteCollectionAsync(int collectionId, Guid ownerId)
    {
        var collection = await _collectionStore.GetCollectionByIdAsync(collectionId);

        if (collection == null)
        {
            throw new KeyNotFoundException(
                $"Коллекция с ID {collectionId} не найдена"
            );
        }

        if (collection.OwnerId != ownerId)
        {
            throw new UnauthorizedAccessException(
                "Удалять коллекцию может только владелец"
            );
        }

        var collectionItems = await _collectionStore
            .GetCollectionItemsByCollectionIdAsync(collectionId);

        var objectIds = collectionItems
            .Select(item => item.ObjectId)
            .Distinct()
            .ToList();

        await _collectionStore.DeleteCollectionAsync(collection);

        foreach (var objectId in objectIds)
        {
            var hasObject = await _collectionStore.UserHasObjectInCollectionsAsync(
                ownerId,
                objectId
            );

            if (!hasObject)
            {
                await _collectionStore.DeleteObjectStatusAsync(
                    ownerId,
                    objectId
                );
            }
        }
    }

    public async Task DeleteCollectionItemAsync(
        int collectionId,
        int itemId,
        Guid ownerId)
    {
        var collection = await _collectionStore.GetCollectionByIdAsync(collectionId);

        if (collection == null)
        {
            throw new KeyNotFoundException(
                $"Коллекция с ID {collectionId} не найдена"
            );
        }

        if (collection.OwnerId != ownerId)
        {
            throw new UnauthorizedAccessException(
                "Удалять объекты из коллекции может только владелец"
            );
        }

        var collectionItem = await _collectionStore.GetCollectionItemByIdAsync(
            collectionId,
            itemId
        );

        if (collectionItem == null)
        {
            throw new KeyNotFoundException(
                $"Элемент с ID {itemId} не найден в коллекции"
            );
        }

        var objectId = collectionItem.ObjectId;

        await _collectionStore.DeleteCollectionItemAsync(collectionItem);

        var hasObjectInOtherCollections =
            await _collectionStore.UserHasObjectInCollectionsAsync(
                ownerId,
                objectId
            );

        if (!hasObjectInOtherCollections)
        {
            await _collectionStore.DeleteObjectStatusAsync(
                ownerId,
                objectId
            );
        }
    }
    public async Task<UserObjectInteractionDto> GetObjectInteractionAsync(
        Guid userId,
        int objectId)
    {
        var interaction = await _collectionStore.GetObjectInteractionAsync(
            userId,
            objectId
        );

        return new UserObjectInteractionDto
        {
            ObjectId = objectId,
            Status = interaction?.Status,
            Rating = interaction?.Rating
        };
    }
    public async Task<ObjectInteraction> UpdateObjectStatusAsync(
        Guid userId,
        int objectId,
        string status)
    {
        var hasObject = await _collectionStore.UserHasObjectInCollectionsAsync(
            userId,
            objectId
        );

        if (!hasObject)
        {
            throw new InvalidOperationException(
                "Объект должен находиться хотя бы в одной вашей коллекции"
            );
        }

        var catalogResponse = await _catalogServiceClient.ResolveCatalogObjectsAsync(
            new ResolveCatalogObjectsRequestDto
            {
                ObjectIds = new List<int> { objectId }
            }
        );

        var catalogObject = catalogResponse.Items.FirstOrDefault();

        if (catalogObject == null)
        {
            throw new KeyNotFoundException(
                $"Объект с ID {objectId} не найден в каталоге"
            );
        }

        if (!catalogObject.Capabilities.SupportsStatus)
        {
            throw new InvalidOperationException(
                "Для категории этого объекта статусы не поддерживаются"
            );
        }

        var isAllowed = catalogObject.Capabilities.AllowedStatuses
            .Contains(status, StringComparer.OrdinalIgnoreCase);

        if (!isAllowed)
        {
            throw new InvalidOperationException(
                $"Статус '{status}' недопустим для этого объекта"
            );
        }

        return await _collectionStore.SaveObjectStatusAsync(
            userId,
            objectId,
            status
        );
    }

    public async Task DeleteObjectStatusAsync(Guid userId, int objectId)
    {
        var hasObject = await _collectionStore.UserHasObjectInCollectionsAsync(
            userId,
            objectId
        );

        if (!hasObject)
        {
            throw new InvalidOperationException(
                "Объект должен находиться хотя бы в одной вашей коллекции"
            );
        }

        await _collectionStore.DeleteObjectStatusAsync(userId, objectId);
    }

    public async Task<ObjectInteraction> UpdateObjectRatingAsync(
        Guid userId,
        int objectId,
        int rating)
    {
        if (rating < 0 || rating > 10)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rating),
                "Оценка должна быть от 0 до 10"
            );
        }

        var catalogResponse = await _catalogServiceClient.ResolveCatalogObjectsAsync(
            new ResolveCatalogObjectsRequestDto
            {
                ObjectIds = new List<int> { objectId }
            }
        );

        var catalogObject = catalogResponse.Items.FirstOrDefault();

        if (catalogObject == null)
        {
            throw new KeyNotFoundException(
                $"Объект с ID {objectId} не найден в каталоге"
            );
        }

        return await _collectionStore.SaveObjectRatingAsync(
            userId,
            objectId,
            rating
        );
    }

    public async Task DeleteObjectRatingAsync(Guid userId, int objectId)
    {
        await _collectionStore.DeleteObjectRatingAsync(userId, objectId);
    }
}
