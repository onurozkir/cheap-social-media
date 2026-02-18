using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using StackExchange.Redis;
using System.Text.Json;
using SocialMedia.Api.Services;
using SocialMedia.Domain.Entities;
using SocialMedia.Domain.Interfaces;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add Services
builder.Services.AddDbContext<SocialMediaDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPostRepository, PostRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// Redis 
var redisHost = Environment.GetEnvironmentVariable("Redis__HostName") ?? "localhost";
builder.Services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect($"{redisHost},abortConnect=false"));

// Memory Cache
builder.Services.AddMemoryCache();

// Background Service for RabbitMQ Consumption
builder.Services.AddHostedService<FeedConsumerService>();

// Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// GetFeed Endpoint
app.MapGet("/feed", async (
    [FromQuery] long userId, 
    [FromQuery] DateTime? cursor, 
    IMemoryCache memoryCache, 
    IConnectionMultiplexer redis, 
    IPostRepository postRepository) =>
{
    // 1. No Cursor -> Check Local RAM (IMemoryCache)
    if (!cursor.HasValue)
    {
        if (memoryCache.TryGetValue("MyFeed", out List<Post>? cachedFeed))
        {
            return Results.Ok(cachedFeed);
        }
        
        // Fallback if local cache empty (cold start) -> fetch from DB
    }

    var db = redis.GetDatabase();
    string redisKey = $"prefetch:{userId}:{cursor?.Ticks ?? 0}";

    // 2. Check Redis for Prefetch (if cursor exists)
    if (cursor.HasValue)
    {
        var cachedData = await db.StringGetAsync(redisKey);
        if (!cachedData.IsNullOrEmpty)
        {
            // Deserialize with ReadOnlySpan optimization (JsonSerializer supports payload natively)
            var posts = JsonSerializer.Deserialize<List<Post>>((byte[])cachedData!);
            return Results.Ok(posts);
        }
    }

    // 3. Fetch from DB (20 items) - Pull + Push Union
    // We assume the repository implementation handles the "Famous OR FeedItem" logic
    var fetchCount = 20;
    var fetchedPosts = await postRepository.GetCombinedFeedAsync(userId, cursor, fetchCount);

    // Split 10 / 10
    var responsePosts = fetchedPosts.Take(10).ToList();
    var prefetchPosts = fetchedPosts.Skip(10).Take(10).ToList();

    // 4. Write Prefetch to Redis (if any)
    if (prefetchPosts.Any())
    {
        // Use the LAST Item's CreatedAt from responsePosts as the Next Cursor
        // So when user requests ?cursor=LastItemDate, we look up THIS key.
        var nextCursor = responsePosts.Last().CreatedAt;
        string nextKey = $"prefetch:{userId}:{nextCursor.Ticks}";

        var serialized = JsonSerializer.SerializeToUtf8Bytes(prefetchPosts);
        await db.StringSetAsync(nextKey, serialized, TimeSpan.FromMinutes(2));
    }

    return Results.Ok(responsePosts);
});


// CreatePost Endpoint
app.MapPost("/post", async ([FromBody] CreatePostRequest request, IPostRepository postRepository) =>
{
    var post = new Post
    {
        Id = DateTime.UtcNow.Ticks,
        UserId = request.UserId,
        Content = request.Content,
        CreatedAt = DateTime.UtcNow,
        LikeCount = 0,
        IsFamousPost = false // Will be recalculated in Repository based on FollowerCount
    };
    
    await postRepository.CreatePostAsync(post);
    return Results.Created($"/post/{post.Id}", post);
});

// CreateUser Endpoint
app.MapPost("/user", async ([FromBody] CreateUserRequest request, IUserRepository userRepository) =>
{
    var user = new User
    {
        FollowerCount = request.FollowerCount
    };
    
    await userRepository.CreateUserAsync(user);
    return Results.Created($"/user/{user.Id}", user);
});
app.Run();
// DTO
record CreatePostRequest(long UserId, string Content);
record CreateUserRequest(long FollowerCount);


