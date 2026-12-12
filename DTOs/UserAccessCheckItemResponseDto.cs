namespace CollectionService.DTOs;

public class UserAccessCheckItemResponseDto
{
    public Guid OwnerId { get; set; }
    public string Section { get; set; } = string.Empty;
    public bool Exists { get; set; }
    public bool Allowed { get; set; }
    public bool IsFriend { get; set; }
    public bool IsBlocked { get; set; }
}
