using Microsoft.EntityFrameworkCore;
using SocialMedia.Domain.Entities;

namespace SocialMedia.Infrastructure.Persistence;

public class SocialMediaDbContext : DbContext
{
    public SocialMediaDbContext(DbContextOptions<SocialMediaDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Post> Posts { get; set; }
    public DbSet<FeedItem> FeedItems { get; set; }
    public DbSet<Follow> Follows { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FollowerCount).IsRequired();
        });

        modelBuilder.Entity<Post>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever(); // Snowflake ID is manually set
            
            // Composite Index for Optimization
            entity.HasIndex(e => new { e.UserId, e.CreatedAt }).IsDescending(false, true); 
            // Note: EF Core 7+ supports syntax for descending. 
            // Postgres default is ASC. We want (UserId ASC, CreatedAt DESC).
            // The syntax above might need adjustment depending on exact EF Core version behaviors or just use raw SQL intuition.
            // Correct fluent API for EF Core 9:
            // .HasIndex(p => new { p.UserId, p.CreatedAt }).IsDescending(false, true) means:
            // UserId: Ascending (false means not descending)
            // CreatedAt: Descending (true means descending)
        });

        modelBuilder.Entity<FeedItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.PostId }); // query optimization for fetching feed
        });

        modelBuilder.Entity<Follow>(entity =>
        {
            entity.HasKey(e => new { e.FollowerId, e.FolloweeId });
        });
    }
}
