namespace CollectionService.DTOs;

public class GetRatingSummariesRequestDto
{
    public List<int> ObjectIds { get; set; } = new List<int>();
}
