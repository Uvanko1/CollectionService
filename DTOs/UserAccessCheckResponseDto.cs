namespace CollectionService.DTOs;

public class UserAccessCheckResponseDto
{
    public List<UserAccessCheckItemResponseDto> Items { get; set; } = new List<UserAccessCheckItemResponseDto>();
}
