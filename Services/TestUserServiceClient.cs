namespace CollectionService.Services;

using CollectionService.DTOs;

public class TestUserServiceClient : IUserServiceClient
{
    public Task<UserServiceDto> IntrospectAsync(string accessToken)
    {
        var userId = accessToken switch
        {
            "owner-token" => Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "test-token" => Guid.Parse("22222222-2222-2222-2222-222222222222"),
            "stranger-token" => Guid.Parse("33333333-3333-3333-3333-333333333333"),
            "blocked-token" => Guid.Parse("44444444-4444-4444-4444-444444444444"),
            _ => (Guid?)null
        };

        return Task.FromResult(new UserServiceDto
        {
            Active = userId.HasValue,
            UserId = userId
        });
    }
}