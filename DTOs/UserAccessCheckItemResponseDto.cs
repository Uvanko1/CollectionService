using System.Text.Json.Serialization;

namespace CollectionService.DTOs;

public class UserAccessCheckItemResponseDto
{
    [JsonPropertyName("owner_id")]
    public Guid OwnerId { get; set; }
    [JsonPropertyName("section")]
    public string Section { get; set; } = string.Empty;
    [JsonPropertyName("exists")]
    public bool Exists { get; set; }
    [JsonPropertyName("allowed")]
    public bool Allowed { get; set; }
    [JsonPropertyName("is_friend")]
    public bool IsFriend { get; set; }
    [JsonPropertyName("is_blocked")]
    public bool IsBlocked { get; set; }
}
