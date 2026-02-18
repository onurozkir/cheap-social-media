using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SocialMedia.Domain.Entities;

namespace SocialMedia.Api.Services;

public class FeedConsumerService : BackgroundService
{
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<FeedConsumerService> _logger;
    private readonly string _hostname;

    public FeedConsumerService(IMemoryCache memoryCache, ILogger<FeedConsumerService> logger)
    {
        _memoryCache = memoryCache;
        _logger = logger;
        _hostname = Environment.GetEnvironmentVariable("POD_NAME") ?? $"API-Pod-{Guid.NewGuid().ToString().Substring(0, 5)}";
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var rabbitHost = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
        var factory = new ConnectionFactory { HostName = rabbitHost };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation($"Attempting to connect to RabbitMQ at {rabbitHost}...");

                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

                await channel.ExchangeDeclareAsync(exchange: "feed_updates", type: ExchangeType.Fanout, cancellationToken: stoppingToken);

                var queueName = (await channel.QueueDeclareAsync(cancellationToken: stoppingToken)).QueueName;
                await channel.QueueBindAsync(queue: queueName, exchange: "feed_updates", routingKey: "", cancellationToken: stoppingToken);

                _logger.LogInformation($"FeedConsumerService connected as {_hostname}. Waiting for updates...");

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (model, ea) =>
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);

                    try
                    {
                        var bundles = JsonSerializer.Deserialize<List<List<Post>>>(message);

                        if (bundles != null && bundles.Count > 0)
                        {
                            int hash = _hostname.Sum(c => c) % bundles.Count;
                            var selectedBundle = bundles[hash];

                            // Cache for 10 minutes
                            _memoryCache.Set("MyFeed", selectedBundle, TimeSpan.FromMinutes(10));

                            _logger.LogInformation($"[{_hostname}] Updated 'MyFeed' cache with {selectedBundle.Count} posts.");
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing feed update");
                    }
                };

                await channel.BasicConsumeAsync(queue: queueName, autoAck: true, consumer: consumer, cancellationToken: stoppingToken);

                // Keep running until cancellation or connection loss
                // If connection is lost, this loop stays active but we might not know immediately unless we monitor connection.
                // For this simple implementation, we just stay here. 
                // If the connection/channel throws/closes, we might strictly relying on the 'await using' disposal.
                // Ideally we monitor connection.Shutdown, but for startup fix, this is enough:
                // We just hold the task here.
                while (!stoppingToken.IsCancellationRequested && connection.IsOpen)
                {
                    await Task.Delay(3000, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ connection failed or lost. Retrying in 5 seconds...");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }
}
 
   