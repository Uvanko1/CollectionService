namespace CollectionService.DTOs;

public class CollectionItemDto
{
    public int Id { get; set; }
    public int ObjectId { get; set; }
    public CatalogObjectDto? Object { get; set; } = new CatalogObjectDto();
    public string ObjectStatus { get; set; } = string.Empty;
}
