using CollectionService.Models.Enums;

namespace CollectionService.DTOs;

public class UpdateCollectionDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public VisibleType? Visibility { get; set; }
}
