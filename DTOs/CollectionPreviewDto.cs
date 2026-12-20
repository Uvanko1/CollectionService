
namespace CollectionService.DTOs;

using CollectionService.Models.Enums;

public class CollectionPreviewDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public VisibleType Visibility { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ItemsCount { get; set; }
}
