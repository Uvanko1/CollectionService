namespace CollectionService.Controllers;
using CollectionService.Services;
using CollectionService.DTOs;
using Microsoft.Extensions.Options;
using CollectionService.Configuration;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;

[ApiController]
[Route("internal")]
public class InternalController : ControllerBase
{
    private readonly CollectionQueryService _collectionQueryService;
    private readonly InternalServiceOptions _internalServiceOptions;

    public InternalController(CollectionQueryService collectionQueryService, 
        IOptions<InternalServiceOptions> internalServiceOptions)
    {
        _collectionQueryService = collectionQueryService;
        _internalServiceOptions = internalServiceOptions.Value;
    }

    [Route("objects/rating-summaries")]
    [HttpPost]
    public async Task<ActionResult<GetRatingSummariesResponseDto>> GetRatingSummaries(
        [FromBody] GetRatingSummariesRequestDto requestDto
    )
    {
        var authorizationHeader = Request.Headers.Authorization.ToString();

        if (
            string.IsNullOrWhiteSpace(_internalServiceOptions.ServiceToken)
            || !AuthenticationHeaderValue.TryParse(
                authorizationHeader,
                out var authorization
            )
            || !string.Equals(
                authorization.Scheme,
                "Bearer",
                StringComparison.OrdinalIgnoreCase
            )
            || string.IsNullOrWhiteSpace(authorization.Parameter)
            || !string.Equals(
                authorization.Parameter,
                _internalServiceOptions.ServiceToken,
                StringComparison.Ordinal
            )
        )
        {
            return Unauthorized(
                ErrorResponseFactory.Create(
                    "UNAUTHORIZED",
                    "Недействительный служебный токен",
                    HttpContext.TraceIdentifier
                )
            );
        }
        var ratingSummaries = await 
            _collectionQueryService.GetRatingSummariesAsync(requestDto.ObjectIds);
        return Ok(ratingSummaries);
    }
}
