namespace CollectionService.Services;
using CollectionService.DTOs;

public interface ICatalogServiceClient
{
    Task<ResolveCatalogObjectsResponseDto> ResolveCatalogObjectsAsync(
        ResolveCatalogObjectsRequestDto request
    );
}
