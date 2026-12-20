using System.Text.Json.Serialization;

namespace CollectionService.DTOs;

public class UserAccessCheckItemDto
{
    [JsonPropertyName("owner_id")]
    public Guid OwnerId { get; set; }
    [JsonPropertyName("section")]
    public string Section { get; set; } = "collection";
    [JsonPropertyName("visibility")]
    public string Visibility { get; set; } = string.Empty;
}
