namespace CollectionService.DTOs;

public class UserAccessCheckItemDto
{
    public Guid OwnerId { get; set; }
    public string Section { get; set; } = "collection";
    public string Visibility { get; set; } = string.Empty;
}
