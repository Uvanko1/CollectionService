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

    public async Task<List<Collection>> GetUserCollectionsAsync(Guid ownerId)
    {
        return await _collectionDbContext.Collections
            .Where(c => c.OwnerId == ownerId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<Collection?> GetCollectionByIdAsync(int id)
    {
        return await _collectionDbContext.Collections
            .FirstOrDefaultAsync(x => x.Id == id);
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
}
