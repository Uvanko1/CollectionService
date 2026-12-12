namespace CollectionService.Services;
using CollectionService.Configuration;
using CollectionService.DTOs;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

public class UserAccessClient : IUserAccessClient
{
    private readonly HttpClient _httpClient;
    private readonly UserServiceOptions _options;

    public UserAccessClient(HttpClient httpClient, IOptions<UserServiceOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
    }

    public async Task<UserAccessCheckResponseDto> CheckUserAccessAsync(UserAccessCheckRequestDto request)
    {
        if (request == null || request.Checks == null || !request.Checks.Any()
        || request.Checks.Count > 100)
        {
            throw new ArgumentException("Некорректный запрос", nameof(request));
        }

        using var message = new HttpRequestMessage(
            HttpMethod.Post,
            _options.AccessCheckEndpoint
        );
        message.Headers.Authorization = 
            new AuthenticationHeaderValue("Bearer", _options.ServiceToken);
        message.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(message);
        response.EnsureSuccessStatusCode();

        var responseData = await response.Content.ReadFromJsonAsync<UserAccessCheckResponseDto>();
        if (responseData == null)
        {
            throw new InvalidOperationException("Ответ сервиса пустой");
        }

        return responseData;
    }
}
