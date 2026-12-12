namespace CollectionService.Services;
using CollectionService.DTOs;

public interface IUserAccessClient
{
    Task<UserAccessCheckResponseDto> CheckUserAccessAsync(UserAccessCheckRequestDto request);
}
