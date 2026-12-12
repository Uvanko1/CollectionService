namespace CollectionService.Services;
using CollectionService.DTOs;
using CollectionService.Configuration;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;

public class CatalogServiceClient : ICatalogServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly CatalogServiceOptions _options;
    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower
    };

    public CatalogServiceClient(HttpClient httpClient, IOptions<CatalogServiceOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
    }
    public async Task<ResolveCatalogObjectsResponseDto> ResolveCatalogObjectsAsync(
        ResolveCatalogObjectsRequestDto request
    )
    {
        using var requestMessage = new HttpRequestMessage(
            HttpMethod.Post,
            _options.ResolveCatalogObjectsEndpoint
        );
        requestMessage.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", _options.ServiceToken);
        requestMessage.Content = new StringContent(
            System.Text.Json.JsonSerializer.Serialize(request, JsonOptions),
            System.Text.Encoding.UTF8,
            "application/json"
        );
        using var response = await _httpClient.SendAsync(requestMessage);
        response.EnsureSuccessStatusCode();
        var responseContent = await response.Content.ReadAsStringAsync();

        var responseData =
            System.Text.Json.JsonSerializer.Deserialize<ResolveCatalogObjectsResponseDto>(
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
