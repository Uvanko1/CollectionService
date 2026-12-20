namespace CollectionService.DTOs;

using CollectionService.Models.Enums;

public class CollectionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public VisibleType Visibility { get; set; }
    public Guid OwnerId { get; set; }
    public CollectionItemsResponseDto Items { get; set; } = new();
}