namespace CollectionService.Configuration;

public class CatalogServiceOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ResolveCatalogObjectsEndpoint { get; set; } = string.Empty;
    public string ServiceToken { get; set; } = string.Empty;
}
