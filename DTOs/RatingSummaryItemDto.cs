namespace CollectionService.DTOs;

public class RatingSummaryItemDto
{
    public int ObjectId { get; set; }
    public RatingDto? RatingSummary { get; set; } = null;
}
