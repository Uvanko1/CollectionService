namespace CollectionService.Models;

public class ObjectInteraction
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public int ObjectId { get; set; }
    public string? Status { get; set; }
    public int? Rating { get; set; }
}
