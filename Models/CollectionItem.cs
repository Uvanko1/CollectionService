namespace CollectionService.Models;

public class CollectionItem
{
    public int Id { get; set; }
    public int ObjectId { get; set; }
    public int CollectionId { get; set; }
    public Collection Collection { get; set; } = null!;
}
