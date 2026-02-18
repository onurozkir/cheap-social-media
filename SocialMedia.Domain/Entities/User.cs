using System;

namespace SocialMedia.Domain.Entities;

public class User
{
    public long Id { get; set; }
    public long FollowerCount { get; set; }

    // Navigation property for posts could be added here if needed, 
    // but for this specific task, we focus on what's requested.
}
