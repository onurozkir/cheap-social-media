using System;

namespace SocialMedia.Domain.Entities;

public class FeedItem
{
    public long Id { get; set; }
    public long UserId { get; set; } // The user who sees this in their feed (Subscriber/Follower)
    public long PostId { get; set; } // The post being shown

    public User User { get; set; } = null!;
    public Post Post { get; set; } = null!;
}
