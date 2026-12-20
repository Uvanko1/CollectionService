namespace CollectionService.DTOs;

public class CollectionItemsResponseDto
{
    public List<CollectionItemDto> Items { get; set; } = new();
    public int? NextCursor { get; set; }
}