namespace CollectionService.Models;

public class ObjectRatingSummary
{
    public int ObjectId { get; set; }
    public double? Average { get; set; } = null;
    public int Count { get; set; } = 0;
}
