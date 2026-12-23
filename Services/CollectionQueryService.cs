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

    
    public async Task<GetUserCollectionsResponseDto> GetUserCollectionsAsync(
        Guid ownerId,
        string? accessToken,
        int limit,
        int? cursor)
    {
        var userCheckRequest = new UserAccessCheckRequestDto
        {
            AccessToken = accessToken,
            Checks = new List<UserAccessCheckItemDto>
            {
                new UserAccessCheckItemDto
                {
                    OwnerId = ownerId,
                    Section = "profile"
                }
            }
        };

        var userCheckResponse = await _userAccessClient
            .CheckUserAccessAsync(userCheckRequest);

        if (userCheckResponse.Items.Count != 1)
        {
            throw new InvalidOperationException(
                "Количество результатов проверки доступа не совпадает с количеством запросов"
            );
        }

        if (!userCheckResponse.Items[0].Exists)
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "USER_NOT_FOUND",
                "Пользователь не найден"
            );
        }

        const int batchSize = 100;

        var response = new List<CollectionPreviewDto>();
        var scanCursor = cursor;

        while (response.Count <= limit)
        {
            var batch = await _collectionStore.GetUserCollectionsBatchAsync(
                ownerId,
                scanCursor,
                batchSize
            );

            if (batch.Count == 0)
            {
                break;
            }

            var request = new UserAccessCheckRequestDto
            {
                AccessToken = accessToken,
                Checks = batch.Select(c => new UserAccessCheckItemDto
                {
                    OwnerId = ownerId,
                    Section = "collection",
                    Visibility = c.Visibility.ToString().ToLowerInvariant()
                }).ToList()
            };

            var accessResponse = await _userAccessClient.CheckUserAccessAsync(request);

            if (accessResponse.Items.Count != batch.Count)
            {
                throw new InvalidOperationException(
                    "Количество результатов проверки доступа не совпадает с количеством запросов"
                );
            }

            for (var i = 0; i < batch.Count; i++)
            {
                if (accessResponse.Items[i].Allowed)
                {
                    response.Add(batch[i]);
                }
            }

            scanCursor = batch[^1].Id;
        }

        var hasNextPage = response.Count > limit;

        var items = response
            .Take(limit)
            .ToList();

        return new GetUserCollectionsResponseDto
        {
            Items = items,
            NextCursor = hasNextPage
                ? items[^1].Id
                : null
        };
    }


    public async Task<CollectionDto> GetCollectionByIdAsync(
        int collectionId,
        string? accessToken,
        int limit,
        int? cursor,
        string? q)
    {
        var collection = await _collectionStore.GetCollectionByIdAsync(collectionId);

        if (collection == null)
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "COLLECTION_NOT_FOUND",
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

        if (!accessResponse.Items[0].Allowed)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "FORBIDDEN",
                $"Доступ к коллекции с ID {collectionId} запрещен"
            );
        }

        const int batchSize = 100;

        var searchQuery = q?.Trim();

        var resultItems = new List<CollectionItemDto>();
        var scanCursor = cursor;
        var hasNextPage = false;

        while (true)
        {
            var batch = await _collectionStore.GetCollectionItemsBatchAsync(
                collectionId,
                scanCursor,
                batchSize
            );

            if (batch.Count == 0)
            {
                break;
            }

            var objectIds = batch
                .Select(item => item.ObjectId)
                .Distinct()
                .ToList();

            var catalogResponse = await _catalogServiceClient
                .ResolveCatalogObjectsAsync(
                    new ResolveCatalogObjectsRequestDto
                    {
                        ObjectIds = objectIds
                    }
                );

            var catalogObjectsById = catalogResponse.Items
                .ToDictionary(item => item.Id);

            var ratingSummaries = await _collectionStore
                .RatingSummariesAsync(objectIds);

            var ratingsByObjectId = ratingSummaries
                .ToDictionary(item => item.ObjectId);

            var interactions = await _collectionStore.GetObjectInteractionsAsync(
                collection.OwnerId,
                objectIds
            );

            var interactionsByObjectId = interactions
                .ToDictionary(item => item.ObjectId);

            foreach (var collectionItem in batch)
            {
                scanCursor = collectionItem.Id;

                if (!catalogObjectsById.TryGetValue(
                    collectionItem.ObjectId,
                    out var catalogObject))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(searchQuery) &&
                    !catalogObject.Title.Contains(
                        searchQuery,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var ratingSummary = ratingsByObjectId.TryGetValue(
                    collectionItem.ObjectId,
                    out var summary)
                    ? new RatingDto
                    {
                        Average = summary.Average,
                        Count = summary.Count
                    }
                    : new RatingDto
                    {
                        Average = null,
                        Count = 0
                    };

                interactionsByObjectId.TryGetValue(
                    collectionItem.ObjectId,
                    out var interaction
                );

                if (resultItems.Count == limit)
                {
                    hasNextPage = true;
                    break;
                }

                resultItems.Add(new CollectionItemDto
                {
                    Id = collectionItem.Id,
                    Object = new ResolvedCatalogObjectDto
                    {
                        Id = catalogObject.Id,
                        Title = catalogObject.Title,
                        CategoryId = catalogObject.CategoryId,
                        ImageUrl = catalogObject.ImageUrl,
                        Capabilities = catalogObject.Capabilities,
                        RatingSummary = ratingSummary
                    },
                    Status = interaction?.Status,
                    Rating = interaction?.Rating
                });
            }

            if (hasNextPage || batch.Count < batchSize)
            {
                break;
            }
        }

        return new CollectionDto
        {
            Id = collection.Id,
            Name = collection.Name,
            Description = collection.Description,
            Visibility = collection.Visibility,
            OwnerId = collection.OwnerId,
            Items = new CollectionItemsResponseDto
            {
                Items = resultItems,
                NextCursor = hasNextPage
                    ? resultItems[^1].Id
                    : null
            }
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
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "COLLECTION_NOT_FOUND",
                $"Коллекция с ID {collectionId} не найдена"
            );
        }
        if (collection.OwnerId != ownerId)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "FORBIDDEN",
                "Операция доступна только владельцу коллекции"
            );
        }
        var itemExists = await _collectionStore.CollectionItemExistsAsync(
            collectionId,
            collectionItemDto.ObjectId
        );

        if (itemExists)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "ALREADY_ADDED",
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
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "OBJECT_NOT_FOUND",
                $"Объект с ID {collectionItemDto.ObjectId} не найден в каталоге"
            );
        }
        var result = await _collectionStore.CreateCollectionItemAsync(collectionItem);
        var response = new CollectionItemDto
        {
            Id = result.Id,
            Object = catalogObject,
            Status = null,
            Rating = null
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
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "COLLECTION_NOT_FOUND",
                $"Коллекция с ID {collectionId} не найдена"
            );
        }
        if (collection.OwnerId != ownerId)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "FORBIDDEN",
                "Операция доступна только владельцу коллекции"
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
            Description = updatedCollection.Description,
            Visibility = updatedCollection.Visibility,
            OwnerId = updatedCollection.OwnerId,
            Items = new CollectionItemsResponseDto
            {
                Items = new List<CollectionItemDto>(),
                NextCursor = null
            }
        };
    }

    public async Task DeleteCollectionAsync(int collectionId, Guid ownerId)
    {
        var collection = await _collectionStore.GetCollectionByIdAsync(collectionId);

        if (collection == null)
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "COLLECTION_NOT_FOUND",
                $"Коллекция с ID {collectionId} не найдена"
            );
        }

        if (collection.OwnerId != ownerId)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "FORBIDDEN",
                "Операция доступна только владельцу коллекции"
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
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "COLLECTION_NOT_FOUND",
                $"Коллекция с ID {collectionId} не найдена"
            );
        }

        if (collection.OwnerId != ownerId)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "FORBIDDEN",
                "Операция доступна только владельцу коллекции"
            );
        }

        var collectionItem = await _collectionStore.GetCollectionItemByIdAsync(
            collectionId,
            itemId
        );

        if (collectionItem == null)
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "COLLECTION_ITEM_NOT_FOUND",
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
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "OBJECT_NOT_IN_COLLECTION",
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
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "OBJECT_NOT_FOUND",
                $"Объект с ID {objectId} не найден в каталоге"
            );
        }

        if (!catalogObject.Capabilities.SupportsStatus)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "STATUS_NOT_SUPPORTED",
                "Для категории этого объекта статусы не поддерживаются"
            );
        }

        var isAllowed = catalogObject.Capabilities.AllowedStatuses
            .Contains(status, StringComparer.OrdinalIgnoreCase);

        if (!isAllowed)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "INVALID_OBJECT_STATUS",
                $"Статус '{status}' недопустим для этого объекта",
                new Dictionary<string, string>
                {
                    ["status"] = $"Статус '{status}' недопустим для этого объекта"
                }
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
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "OBJECT_NOT_IN_COLLECTION",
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
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "INVALID_RATING",
                "Оценка должна быть от 0 до 10",
                new Dictionary<string, string>
                {
                    ["rating"] = "Оценка должна быть от 0 до 10"
                }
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
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "OBJECT_NOT_FOUND",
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
