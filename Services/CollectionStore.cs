namespace CollectionService.Services;
using Microsoft.EntityFrameworkCore;
using CollectionService.Data;
using CollectionService.Models;
using CollectionService.DTOs;


public class CollectionStore
{
    private readonly CollectionDbContext _collectionDbContext;
    public CollectionStore(CollectionDbContext collectionDbContext)
    {
        _collectionDbContext = collectionDbContext;
    }

    public async Task<Collection> CreateCollectionAsync(Collection collection)
    {
        _collectionDbContext.Collections.Add(collection);
        await _collectionDbContext.SaveChangesAsync();
        return collection;
    }

    public async Task<List<CollectionPreviewDto>> GetUserCollectionsBatchAsync(
        Guid ownerId,
        int? cursor,
        int batchSize)
    {
        var query = _collectionDbContext.Collections
            .Where(c => c.OwnerId == ownerId);

        if (cursor.HasValue)
        {
            query = query.Where(c => c.Id < cursor.Value);
        }

        return await query
            .OrderByDescending(c => c.Id)
            .Take(batchSize)
            .Select(c => new CollectionPreviewDto
            {
                Id = c.Id,
                Name = c.Name,
                Visibility = c.Visibility,
                CreatedAt = c.CreatedAt,
                ItemsCount = c.Items.Count
            })
            .ToListAsync();
    }

    public async Task<Collection?> GetCollectionByIdAsync(int id)
    {
        return await _collectionDbContext.Collections
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<List<CollectionItem>> GetCollectionItemsBatchAsync(
        int collectionId,
        int? cursor,
        int batchSize)
    {
        var query = _collectionDbContext.CollectionItems
            .Where(x => x.CollectionId == collectionId);

        if (cursor.HasValue)
        {
            query = query.Where(x => x.Id < cursor.Value);
        }

        return await query
            .OrderByDescending(x => x.Id)
            .Take(batchSize)
            .ToListAsync();
    }

    public async Task<List<CollectionItem>> GetCollectionItemsByCollectionIdAsync(int collectionId)
    {
        return await _collectionDbContext.CollectionItems
            .Where(x => x.CollectionId == collectionId)
            .ToListAsync();
    }

    public async Task<CollectionItem?> GetCollectionItemByIdAsync(int collectionId, int itemId)
    {
        return await _collectionDbContext.CollectionItems
            .FirstOrDefaultAsync(x => x.CollectionId == collectionId && x.Id == itemId);
    }

    public async Task<Collection> UpdateCollectionAsync(Collection collection)
    {
        _collectionDbContext.Collections.Update(collection);
        await _collectionDbContext.SaveChangesAsync();
        return collection;
    }

    public async Task DeleteCollectionAsync(Collection collection)
    {
        _collectionDbContext.Collections.Remove(collection);
        await _collectionDbContext.SaveChangesAsync();
    }

    public async Task<CollectionItem> CreateCollectionItemAsync(CollectionItem collectionItem)
    {
        _collectionDbContext.CollectionItems.Add(collectionItem);
        await _collectionDbContext.SaveChangesAsync();
        return collectionItem;
    }

    public async Task DeleteCollectionItemAsync(CollectionItem collectionItem)
    {
        _collectionDbContext.CollectionItems.Remove(collectionItem);
        await _collectionDbContext.SaveChangesAsync();
    }

    public async Task<List<ObjectRatingSummary>> RatingSummariesAsync(List<int> objectIds)
    {
        return await _collectionDbContext.ObjectInteractions
            .Where(x => objectIds.Contains(x.ObjectId) && x.Rating.HasValue)
            .GroupBy(x => x.ObjectId)
            .Select(g => new ObjectRatingSummary
            {
                ObjectId = g.Key,
                Average = g.Average(x => x.Rating),
                Count = g.Count()
            })
            .ToListAsync();
    }

    public async Task<bool> CollectionItemExistsAsync(
        int collectionId,
        int objectId
    )
    {
        return await _collectionDbContext.CollectionItems
            .AnyAsync(x =>
                x.CollectionId == collectionId &&
                x.ObjectId == objectId
            );
    }

    public async Task<List<ObjectInteraction>> GetObjectInteractionsAsync(
        Guid userId,
        List<int> objectIds)
    {
        return await _collectionDbContext.ObjectInteractions
            .Where(x => objectIds.Contains(x.ObjectId) && x.UserId == userId)
            .ToListAsync();
    }

    public async Task<ObjectInteraction> SaveObjectInteractionAsync(
        ObjectInteraction interaction)
    {
        var existObject = await GetObjectInteractionsAsync(
            interaction.UserId,
            [interaction.ObjectId]
        );
        if (existObject.FirstOrDefault() == null)
        {
            _collectionDbContext.ObjectInteractions.Add(interaction);
            await _collectionDbContext.SaveChangesAsync();
            return interaction;
        }
        else
        {
            var response = existObject.First();
            response.Status = interaction.Status;
            response.Rating = interaction.Rating;
            await _collectionDbContext.SaveChangesAsync();
            return response;
        }
    }

    public async Task<ObjectInteraction?> GetObjectInteractionAsync(
        Guid userId,
        int objectId)
    {
        return await _collectionDbContext.ObjectInteractions
            .FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.ObjectId == objectId
            );
    }

    public async Task<bool> UserHasObjectInCollectionsAsync(
        Guid userId,
        int objectId)
    {
        return await _collectionDbContext.CollectionItems
            .AnyAsync(item =>
                item.ObjectId == objectId &&
                _collectionDbContext.Collections.Any(collection =>
                    collection.Id == item.CollectionId &&
                    collection.OwnerId == userId
                )
            );
    }
    public async Task<ObjectInteraction> SaveObjectStatusAsync(
        Guid userId,
        int objectId,
        string status)
    {
        var interaction = await _collectionDbContext.ObjectInteractions
            .FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.ObjectId == objectId
            );

        if (interaction == null)
        {
            interaction = new ObjectInteraction
            {
                UserId = userId,
                ObjectId = objectId,
                Status = status
            };

            _collectionDbContext.ObjectInteractions.Add(interaction);
        }
        else
        {
            interaction.Status = status;
        }

        await _collectionDbContext.SaveChangesAsync();

        return interaction;
    }

    public async Task<bool> DeleteObjectStatusAsync(Guid userId, int objectId)
    {
        var interaction = await _collectionDbContext.ObjectInteractions
            .FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.ObjectId == objectId
            );

        if (interaction == null || interaction.Status == null)
        {
            return false;
        }

        interaction.Status = null;

        if (interaction.Rating == null)
        {
            _collectionDbContext.ObjectInteractions.Remove(interaction);
        }

        await _collectionDbContext.SaveChangesAsync();

        return true;
    }

    public async Task<ObjectInteraction> SaveObjectRatingAsync(
        Guid userId,
        int objectId,
        int rating)
    {
        var interaction = await _collectionDbContext.ObjectInteractions
            .FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.ObjectId == objectId
            );

        if (interaction == null)
        {
            interaction = new ObjectInteraction
            {
                UserId = userId,
                ObjectId = objectId,
                Rating = rating
            };

            _collectionDbContext.ObjectInteractions.Add(interaction);
        }
        else
        {
            interaction.Rating = rating;
        }

        await _collectionDbContext.SaveChangesAsync();

        return interaction;
    }
    public async Task DeleteObjectRatingAsync(Guid userId, int objectId)
    {
        var interaction = await _collectionDbContext.ObjectInteractions
            .FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.ObjectId == objectId
            );

        if (interaction == null || interaction.Rating == null)
        {
            return;
        }

        interaction.Rating = null;

        if (interaction.Status == null)
        {
            _collectionDbContext.ObjectInteractions.Remove(interaction);
        }

        await _collectionDbContext.SaveChangesAsync();
    }
}
