namespace CollectionService.Services;
using CollectionService.DTOs;

public class TestUserAccessClient : IUserAccessClient
{
    public Task<UserAccessCheckResponseDto> CheckUserAccessAsync(UserAccessCheckRequestDto request)
    {
        var userId = GetUserId(request.AccessToken);
        var response = new UserAccessCheckResponseDto();
        foreach (var check in request.Checks)
        {
            var exists = UserExists(check.OwnerId);
            var isBlocked = IsBlocked(userId, check.OwnerId);
            var isFriend = AreFriends(userId, check.OwnerId);

            var allowed = IsAllowed(
                userId,
                check.OwnerId,
                check.Visibility,
                exists,
                isFriend,
                isBlocked
            );

            var itemResponse = new UserAccessCheckItemResponseDto
            {
                OwnerId = check.OwnerId,
                Section = check.Section,
                Exists = exists,
                Allowed = allowed,
                IsFriend = isFriend,
                IsBlocked = isBlocked
            };

            response.Items.Add(itemResponse);
        }

        return Task.FromResult(response);
    }

    private Guid? GetUserId(string? accessToken)
    {
        return accessToken switch
        {
            "owner-token" => Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "test-token" => Guid.Parse("22222222-2222-2222-2222-222222222222"),
            "stranger-token" => Guid.Parse("33333333-3333-3333-3333-333333333333"),
            "blocked-token" => Guid.Parse("44444444-4444-4444-4444-444444444444"),
            _ => null
        };
    }

    private bool UserExists(Guid ownerId)
    {
        return ownerId == Guid.Parse("11111111-1111-1111-1111-111111111111")
            || ownerId == Guid.Parse("22222222-2222-2222-2222-222222222222")
            || ownerId == Guid.Parse("33333333-3333-3333-3333-333333333333")
            || ownerId == Guid.Parse("44444444-4444-4444-4444-444444444444");
    }

    private bool IsBlocked(Guid? userId, Guid ownerId)
    {
        return userId == Guid.Parse("44444444-4444-4444-4444-444444444444")
            && ownerId == Guid.Parse("11111111-1111-1111-1111-111111111111");
    }

    private bool AreFriends(Guid? userId, Guid ownerId)
    {
        return userId == Guid.Parse("22222222-2222-2222-2222-222222222222")
            && ownerId == Guid.Parse("11111111-1111-1111-1111-111111111111");
    }

    private bool IsAllowed(
    Guid? userId,
    Guid ownerId,
    string visibility,
    bool exists,
    bool isFriend,
    bool isBlocked)
    {
        if (!exists || isBlocked)
            return false;

        if (userId == ownerId)
            return true;

        return visibility switch
        {
            "public" => true,
            "friends" => isFriend,
            "private" => false,
            _ => false
        };
    }
}
