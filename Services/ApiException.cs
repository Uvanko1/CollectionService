namespace CollectionService.Services;

public class ApiException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }
    public Dictionary<string, string>? Fields { get; }

    public ApiException(
        int statusCode,
        string errorCode,
        string message,
        Dictionary<string, string>? fields = null) : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        Fields = fields;
    }
}