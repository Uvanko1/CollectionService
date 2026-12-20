namespace CollectionService.DTOs;

public class CollectionItemDto
{
    public int Id { get; set; }
    public ResolvedCatalogObjectDto Object { get; set; } = null!;
    public string? Status { get; set; }
    public int? Rating { get; set; }
}