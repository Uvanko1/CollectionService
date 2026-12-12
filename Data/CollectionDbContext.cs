namespace CollectionService.Data;

using CollectionService.Models;
using Microsoft.EntityFrameworkCore;

public class CollectionDbContext : DbContext
{
    public CollectionDbContext(DbContextOptions<CollectionDbContext> options)
        : base(options)
    {
    }

    public DbSet<Collection> Collections => Set<Collection>();

    public DbSet<CollectionItem> CollectionItems => Set<CollectionItem>();
    public DbSet<ObjectInteraction> ObjectInteractions => Set<ObjectInteraction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Collection>(entity =>
        {
            entity.ToTable("collections");

            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);
            
            entity.Property(x => x.Description)
                .HasMaxLength(1000);

            entity.HasMany(x => x.Items)
                .WithOne(x => x.Collection)
                .HasForeignKey(x => x.CollectionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.OwnerId);
            
        });

        modelBuilder.Entity<CollectionItem>(entity =>
        {
            entity.ToTable("collection_items");

            entity.HasIndex(x => new { x.CollectionId, x.ObjectId })
                .IsUnique();
        });

        modelBuilder.Entity<ObjectInteraction>(entity =>
        {
            entity.ToTable("object_interactions");

            entity.HasIndex(x => new { x.UserId, x.ObjectId })
                .IsUnique();

            entity.Property(x => x.Rating);
            entity.Property(x => x.Status);

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_object_interactions_rating",
                "\"Rating\" IS NULL OR (\"Rating\" >= 0 AND \"Rating\" <= 10)"
            ));
        });
    }
}
