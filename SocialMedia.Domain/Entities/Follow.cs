namespace SocialMedia.Domain.Entities;

public class Follow
{
    public long FollowerId { get; set; }
    public long FolloweeId { get; set; }

    // Navigation properties can be added if needed
    public User Follower { get; set; } = null!;
    public User Followee { get; set; } = null!;
}
