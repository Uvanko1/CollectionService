
namespace CollectionService.DTOs;

public class GetUserCollectionsResponseDto
{
    public List<CollectionPreviewDto> Items { get; set; } = new();
    public int? NextCursor { get; set; }
}
