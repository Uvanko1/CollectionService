namespace CollectionService.DTOs;

public class ResolvedCatalogObjectDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string? ImageUrl { get; set; }
    public CapabilityDto Capabilities { get; set; } = new CapabilityDto();
    public RatingDto? RatingSummary { get; set; }
}