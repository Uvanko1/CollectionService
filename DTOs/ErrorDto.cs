namespace CollectionService.DTOs;

public class ErrorDto
{
    public string code { get; set; } = string.Empty;
    public string message { get; set; } = string.Empty;
    public Dictionary<string, string>? fields { get; set; }
}
