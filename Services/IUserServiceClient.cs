namespace CollectionService.Services;
using CollectionService.DTOs;

public interface IUserServiceClient
{
    Task<UserServiceDto> IntrospectAsync(string token);
}
