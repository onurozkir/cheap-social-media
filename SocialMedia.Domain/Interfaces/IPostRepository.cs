using System.Threading.Tasks;
using SocialMedia.Domain.Entities;

namespace SocialMedia.Domain.Interfaces;

public interface IPostRepository
{
    Task CreatePostAsync(Post post);
    Task<List<Post>> GetTopViralPostsAsync(int count);
    Task<List<Post>> GetCombinedFeedAsync(long userId, DateTime? cursor, int count);
}
