using System.Text.Json.Serialization;

namespace CollectionService.DTOs;

public class UserServiceDto
{
    [JsonPropertyName("active")]
    public bool Active { get; set; }
    [JsonPropertyName("user_id")]
    public Guid? UserId { get; set; }
}
