using System.ComponentModel.DataAnnotations;

namespace CollectionService.Models;
using Enums;

public class Collection
{
    public int Id { get; set; }
    public Guid OwnerId { get; set; }
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public VisibleType Visibility { get; set; } = VisibleType.Private;
    public List<CollectionItem> Items { get; set; } = new List<CollectionItem>();
}
