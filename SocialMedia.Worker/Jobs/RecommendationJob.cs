using System.Text;
using System.Text.Json;
using Quartz;
using RabbitMQ.Client;
using SocialMedia.Domain.Entities;
using SocialMedia.Domain.Interfaces;

namespace SocialMedia.Worker.Jobs;

public class RecommendationJob : IJob
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RecommendationJob> _logger;

    public RecommendationJob(IServiceProvider serviceProvider, ILogger<RecommendationJob> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("RecommendationJob starting at: {time}", DateTimeOffset.Now);

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var postRepository = scope.ServiceProvider.GetRequiredService<IPostRepository>();

            // 1. Fetch Data
            var topPosts = await postRepository.GetTopViralPostsAsync(5);
            
            // Mock Ad
            var adPost = new Post
            {
                Id = 999999,
                Content = "Buy our totally real product!",
                IsFamousPost = true,
                LikeCount = 1000000,
                UserId = 0,
                CreatedAt = DateTime.UtcNow
            };

            var allContent = new List<Post>(topPosts) { adPost };

            // 2. Create 10 Bundles
            // Requirement: "Pod'ların farklı datalar alması için... 10 farklı Bundle"
            // We will create a list of bundles. Each bundle serves as a "Feed Option".
            var bundles = new List<List<Post>>();
            for (int i = 0; i < 10; i++)
            {
                // Simple shuffling/rotation to make them "different"
                var shuffled = allContent.OrderBy(x => Guid.NewGuid()).ToList();
                bundles.Add(shuffled);
            }

            // 3. Publish to RabbitMQ Fanout
            // Assuming connection is handled here or injected. 
            // For simplicity in a job, we'll create a connection (or better, inject a Singleton connection)
            // But let's follow the standard "using" pattern for safety if no singleton is set up.
            // Ideally, ConnectionFactory should be a Singleton service.
            
            var rabbitHost = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
            var factory = new ConnectionFactory { HostName = rabbitHost };
            using var connection = await factory.CreateConnectionAsync();
            using var channel = await connection.CreateChannelAsync();

            await channel.ExchangeDeclareAsync(exchange: "feed_updates", type: ExchangeType.Fanout);

            var message = JsonSerializer.Serialize(bundles);
            var body = Encoding.UTF8.GetBytes(message);

            var props = new BasicProperties();
            
            // "Bundle" header or just payload? 
            // The requirement says: "RabbitMQ mesajı içinde 10 farklı 'Bundle' (paket) göndersin."
            // So the payload IS the 10 bundles.
            
            await channel.BasicPublishAsync(exchange: "feed_updates", routingKey: "", mandatory: false, basicProperties: props, body: body);

            _logger.LogInformation("Published 10 bundles to 'feed_updates' fanout.");

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RecommendationJob");
        }
    }
}
