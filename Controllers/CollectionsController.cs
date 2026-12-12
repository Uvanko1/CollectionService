using CollectionService.Services;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using CollectionService.Models.Enums;
using CollectionService.DTOs;

namespace CollectionService.Controllers;

[ApiController]
[Route("collections")]
public class CollectionsController : ControllerBase
{
    private readonly IUserServiceClient _userServiceClient;
    private readonly CollectionQueryService _collectionQueryService;

    public CollectionsController(
        IUserServiceClient userServiceClient,
        CollectionQueryService collectionQueryService)
    {
        _collectionQueryService = collectionQueryService;
        _userServiceClient = userServiceClient;
    }

    private async Task<Guid?> GetAuthorizedUserIdAsync()
    {
        var authorizationHeader = Request.Headers.Authorization.ToString();

        if (!AuthenticationHeaderValue.TryParse(
            authorizationHeader,
            out var authorization
        ) || !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase
        ) || string.IsNullOrWhiteSpace(authorization.Parameter))
        {
            return null;
        }
        var accessToken = authorization.Parameter;
        var user = await _userServiceClient.IntrospectAsync(accessToken);

        if (!user.Active || !user.UserId.HasValue)
        {
            return null;
        }
        return user.UserId;
    }

    private string? GetAccessTokenFromHeader()
    {
        var authorizationHeader = Request.Headers.Authorization.ToString();

        if (!AuthenticationHeaderValue.TryParse(
            authorizationHeader,
            out var authorization
        ) || !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase
        ) || string.IsNullOrWhiteSpace(authorization.Parameter))
        {
            return null;
        }
        return authorization.Parameter;
    }

    [HttpPost]
    public async Task<IActionResult> CreateCollection([FromBody] CreateCollectionDto collectionDto)
    {
        var ownerId = await GetAuthorizedUserIdAsync();

        if (!ownerId.HasValue)
        {
            return Unauthorized(
                ErrorResponseFactory.Create(
                    "UNAUTHORIZED",
                    "Недействительный токен пользователя",
                    HttpContext.TraceIdentifier
                )
            );
        }

        var collection = await _collectionQueryService.CreateCollectionAsync(collectionDto, ownerId.Value);

        return CreatedAtAction(
            nameof(GetUserCollections),
            new { id = ownerId.Value },
            collection
        );
    }

    [Route("/users/{id}/collections")]
    [HttpGet]
    public async Task<IActionResult> GetUserCollections([FromRoute] Guid id)
    {
        var accessToken = GetAccessTokenFromHeader();
        var collections = 
            await _collectionQueryService.GetUserCollectionsAsync(id, accessToken);
        return Ok(collections);
    }
    [Route("{id}")]
    [HttpGet]
    public async Task<IActionResult> GetCollectionById([FromRoute] int id)
    {
        var accessToken = GetAccessTokenFromHeader();

        var collection = await _collectionQueryService.GetCollectionByIdAsync(
            id,
            accessToken
        );

        return Ok(collection);
    }

    [Route("{id}/items")]
    [HttpPost]
    public async Task<ActionResult<CollectionItemDto>> AddCollectionItem(
        [FromRoute] int id, 
        [FromBody] CreateCollectionItemDto collectionItemDto
    )
    {
        var ownerId = await GetAuthorizedUserIdAsync();

        if (!ownerId.HasValue)
        {
            return Unauthorized(
                ErrorResponseFactory.Create(
                    "UNAUTHORIZED",
                    "Недействительный токен пользователя",
                    HttpContext.TraceIdentifier
                )
            );
        }

        var collectionItem = await _collectionQueryService.AddCollectionItemAsync(
            id,
            collectionItemDto,
            ownerId.Value
        );

        return CreatedAtAction(
            nameof(GetCollectionById),
            new { id = id },
            collectionItem
        );
    }

    [Route("{id}")]
    [HttpPut]
    public async Task<IActionResult> UpdateCollection(
        [FromRoute] int id,
        [FromQuery] string? name,
        [FromQuery] string? description,
        [FromQuery] VisibleType? visibility
    )
    {
        var ownerId = await GetAuthorizedUserIdAsync();
        if (!ownerId.HasValue)
        {
            return Unauthorized(
                ErrorResponseFactory.Create(
                    "UNAUTHORIZED",
                    "Недействительный токен пользователя",
                    HttpContext.TraceIdentifier
                )
            );
        }
        var updateCollectionDto = new UpdateCollectionDto
        {
            Name = name,
            Description = description,
            Visibility = visibility
        };
        var response = await _collectionQueryService.UpdateCollectionAsync(id, updateCollectionDto, ownerId.Value);
        return Ok(response);
    }

    [Route("{id}")]
    [HttpDelete]
    public async Task<IActionResult> DeleteCollection([FromRoute] int id)
    {
        var ownerId = await GetAuthorizedUserIdAsync();
        if (!ownerId.HasValue)
        {
            return Unauthorized(
                ErrorResponseFactory.Create(
                    "UNAUTHORIZED",
                    "Недействительный токен пользователя",
                    HttpContext.TraceIdentifier
                )
            );
        }
        await _collectionQueryService.DeleteCollectionAsync(id, ownerId.Value);
        return NoContent();
    }

    [Route("{id}/items/{item_id}")]
    [HttpDelete]
    public async Task<IActionResult> DeleteCollectionItem(
        [FromRoute] int id,
        [FromRoute] int item_id
    )
    {
        var ownerId = await GetAuthorizedUserIdAsync();
        if (!ownerId.HasValue)
        {
            return Unauthorized(
                ErrorResponseFactory.Create(
                    "UNAUTHORIZED",
                    "Недействительный токен пользователя",
                    HttpContext.TraceIdentifier
                )
            );
        }
        await _collectionQueryService.DeleteCollectionItemAsync(id, item_id, ownerId.Value);
        return NoContent();
    }
}
