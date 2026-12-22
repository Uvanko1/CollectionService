
namespace CollectionService.Services;

using CollectionService.Configuration;
using CollectionService.DTOs;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;

public class UserAccessClient : IUserAccessClient
{
    private readonly HttpClient _httpClient;
    private readonly UserServiceOptions _options;

    public UserAccessClient(
        HttpClient httpClient,
        IOptions<UserServiceOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
    }

    public async Task<UserAccessCheckResponseDto> CheckUserAccessAsync(
        UserAccessCheckRequestDto request)
    {
        if (request == null ||
            request.Checks == null ||
            !request.Checks.Any() ||
            request.Checks.Count > 100)
        {
            throw new ArgumentException(
                "Некорректный запрос",
                nameof(request)
            );
        }

        using var message = new HttpRequestMessage(
            HttpMethod.Post,
            _options.AccessCheckEndpoint
        );

        message.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                _options.ServiceToken
            );

        message.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(message);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();

            var errorCode = response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "UNAUTHORIZED",
                HttpStatusCode.ServiceUnavailable => "SERVICE_UNAVAILABLE",
                _ => "USER_SERVICE_ERROR"
            };

            var errorMessage = "Ошибка при проверке доступа через UserService";

            if (!string.IsNullOrWhiteSpace(errorContent))
            {
                try
                {
                    using var document = JsonDocument.Parse(errorContent);

                    if (document.RootElement.TryGetProperty(
                        "error",
                        out var errorElement))
                    {
                        if (errorElement.TryGetProperty(
                            "code",
                            out var codeElement))
                        {
                            errorCode = codeElement.GetString() ?? errorCode;
                        }

                        if (errorElement.TryGetProperty(
                            "message",
                            out var messageElement))
                        {
                            errorMessage =
                                messageElement.GetString() ?? errorMessage;
                        }
                    }
                }
                catch (JsonException)
                {
                }
            }

            throw new ApiException(
                StatusCodes.Status502BadGateway,
                errorCode,
                errorMessage
            );
        }

        var responseData = await response.Content
            .ReadFromJsonAsync<UserAccessCheckResponseDto>();

        if (responseData == null)
        {
            throw new InvalidOperationException(
                "Ответ сервиса пустой"
            );
        }

        return responseData;
    }
}
