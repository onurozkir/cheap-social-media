using Microsoft.EntityFrameworkCore;
using SocialMedia.Domain.Entities;
using SocialMedia.Domain.Interfaces;
using SocialMedia.Infrastructure.Persistence;

namespace SocialMedia.Infrastructure.Repositories;

public class PostRepository : IPostRepository
{
    private readonly SocialMediaDbContext _context;

    public PostRepository(SocialMediaDbContext context)
    {
        _context = context;
    }

    public async Task CreatePostAsync(Post post)
    {
        // 1. Check User Follower Count to determine Fame
        // We use GetById or FindAsync. Since we need to check FollowerCount, we need the user entity.
        var user = await _context.Users
            .AsNoTracking() // Read-only for checking
            .FirstOrDefaultAsync(u => u.Id == post.UserId);

        if (user == null)
        {
            // In a real app, this might validly throw or return failure. 
            // For this task, we assume user exists or throw basic exception.
            throw new InvalidOperationException($"User with ID {post.UserId} not found.");
        }

        // 2. Set IsFamousPost
        bool isFamous = user.FollowerCount > 50000;
        post.IsFamousPost = isFamous;

        // 3. Add Post to context
        _context.Posts.Add(post);

        // 4. Push Model (Fan-out) logic for verifying "Fan" (Normal) users
        // If the user is NOT famous, we push the post to all followers' feeds.
        if (!isFamous)
        {
            // Fetch all followers of this user
            var followerIds = await _context.Follows
                .Where(f => f.FolloweeId == post.UserId)
                .Select(f => f.FollowerId)
                .ToListAsync();

            // Create FeedItems (Bulk Insert Strategy would be better for performance, but AddRange is fine for demo)
            var feedItems = followerIds.Select(followerId => new FeedItem
            {
                UserId = followerId, // The follower receives the feed item
                PostId = post.Id
            });

            _context.FeedItems.AddRange(feedItems);
        }

        // 5. Commit Transaction
        await _context.SaveChangesAsync();
    }

    public async Task<List<Post>> GetTopViralPostsAsync(int count)
    {
        return await _context.Posts
            .AsNoTracking()
            .OrderByDescending(p => p.LikeCount)
            .Take(count)
            .ToListAsync();
    }

    public async Task<List<Post>> GetCombinedFeedAsync(long userId, DateTime? cursor, int count)
    {
        // Union Logic: 
        // 1. Posts where I follow the user (Push Model -> FeedItem)
        // 2. Posts that are Famous (Pull Model -> Post.IsFamous = true)
        
        // Note: For simplicity and performance in this demo, we will query both and union in memory or LINQ.
        // A real high-scale system typically uses a materialized view or specialized search engine (Elasticsearch).
        // Here we use EF Core Union or just separate queries if Union is complex with different types (though both map to Post in end).

        // Actually, FeedItem contains PostId. 
        // Let's do a join or easier: 
        //  Select Post.* From Posts p 
        //  Left Join FeedItems f on f.PostId = p.Id
        //  Where (f.UserId = @me) OR (p.IsFamous = true)
        
        // Cursor logic: CreatedAt < cursor
        
        var query = _context.Posts.AsNoTracking();

        if (cursor.HasValue)
        {
            query = query.Where(p => p.CreatedAt < cursor.Value);
        }

        // Optimized Filter:
        // We need Posts that are either Famous OR exist in FeedItems for this user.
        // This predicate can be complex for SQL optimization. 
        // "Where exists (select 1 from FeedItems f where f.PostId = p.Id and f.UserId = @u) OR p.IsFamous"
        
        query = query.Where(p => p.IsFamousPost || _context.FeedItems.Any(f => f.PostId == p.Id && f.UserId == userId));

        return await query
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync();
    }
}
