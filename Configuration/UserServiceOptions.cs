namespace CollectionService.Configuration;

public class UserServiceOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string IntrospectEndpoint { get; set; } = "/internal/auth/introspect";
    public string AccessCheckEndpoint { get; set; } = "/internal/users/access-check";
    public string ServiceToken { get; set; } = string.Empty;
}