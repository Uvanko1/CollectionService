namespace CollectionService.DTOs;

public class UserAccessCheckRequestDto
{
    public string? AccessToken { get; set; }
    public List<UserAccessCheckItemDto> Checks { get; set; } = new List<UserAccessCheckItemDto>();
}
