namespace CollectionService.DTOs;

public class CollectionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<CatalogObjectDto> Items { get; set; } = null!;
}
