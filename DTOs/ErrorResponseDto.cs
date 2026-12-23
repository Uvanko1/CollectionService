namespace CollectionService.DTOs;

public class ErrorResponseDto
{
    public ErrorDto error { get; set; } = new ErrorDto();
    public string request_id { get; set; } = string.Empty;
    public Dictionary<string, string>? fields { get; set; }
}
