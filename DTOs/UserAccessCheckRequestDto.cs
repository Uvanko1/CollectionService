using System.Text.Json.Serialization;

namespace CollectionService.DTOs;

public class UserAccessCheckRequestDto
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; set; }
    [JsonPropertyName("checks")]
    public List<UserAccessCheckItemDto> Checks { get; set; } = new List<UserAccessCheckItemDto>();
}
