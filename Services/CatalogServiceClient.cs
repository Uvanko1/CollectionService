namespace CollectionService.Services;

using CollectionService.DTOs;
using CollectionService.Configuration;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

public class CatalogServiceClient : ICatalogServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly CatalogServiceOptions _options;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public CatalogServiceClient(
        HttpClient httpClient,
        IOptions<CatalogServiceOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
    }

    public async Task<ResolveCatalogObjectsResponseDto> ResolveCatalogObjectsAsync(
        ResolveCatalogObjectsRequestDto request)
    {
        using var requestMessage = new HttpRequestMessage(
            HttpMethod.Post,
            _options.ResolveCatalogObjectsEndpoint
        );

        requestMessage.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", _options.ServiceToken);

        requestMessage.Content = new StringContent(
            JsonSerializer.Serialize(request, JsonOptions),
            Encoding.UTF8,
            "application/json"
        );

        using var response = await _httpClient.SendAsync(requestMessage);

        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            string errorCode = "CATALOG_SERVICE_ERROR";
            string message = "CatalogService вернул ошибку.";

            try
            {
                using var document = JsonDocument.Parse(responseContent);

                if (document.RootElement.TryGetProperty("error", out var errorElement))
                {
                    if (errorElement.TryGetProperty("code", out var codeElement) &&
                        codeElement.ValueKind == JsonValueKind.String)
                    {
                        errorCode = codeElement.GetString() ?? errorCode;
                    }

                    if (errorElement.TryGetProperty("message", out var messageElement) &&
                        messageElement.ValueKind == JsonValueKind.String)
                    {
                        message = messageElement.GetString() ?? message;
                    }
                }
            }
            catch (JsonException)
            {
                // Ответ не соответствует ожидаемому формату ошибки.
            }

            throw new ApiException(
                StatusCodes.Status502BadGateway,
                errorCode,
                message
            );
        }

        var responseData =
            JsonSerializer.Deserialize<ResolveCatalogObjectsResponseDto>(
                responseContent,
                JsonOptions
            );

        if (responseData == null)
        {
            throw new InvalidOperationException("Ответ CatalogService пустой");
        }

        return responseData;
    }
}
