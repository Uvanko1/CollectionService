namespace CollectionService.DTOs;

public class CatalogObjectDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string? ImageUrl { get; set; } = null;
}
