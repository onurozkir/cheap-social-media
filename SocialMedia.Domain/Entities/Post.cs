using System;

namespace SocialMedia.Domain.Entities;

public class Post
{
    public long Id { get; set; } // Snowflake ID
    public long UserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsFamousPost { get; set; }
    public long LikeCount { get; set; }

    public User User { get; set; } = null!;
}
