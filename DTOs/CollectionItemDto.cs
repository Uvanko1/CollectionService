namespace CollectionService.DTOs;

public class CollectionItemDto
{
    public int Id { get; set; }
    public int ObjectId { get; set; }
    public ResolvedCatalogObjectDto? Object { get; set; } = new ResolvedCatalogObjectDto();
    public string ObjectStatus { get; set; } = string.Empty;
}
