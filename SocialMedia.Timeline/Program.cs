using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SocialMedia.Domain.Entities;

// Setup Memory Cache
var memoryCache = new MemoryCache(new MemoryCacheOptions());

// Simulate Hostname
string hostname = $"Timeline-Pod-{Guid.NewGuid().ToString().Substring(0, 5)}";
Console.WriteLine($"[Timeline Service] Starting as {hostname}...");

var factory = new ConnectionFactory { HostName = "localhost" };
using var connection = await factory.CreateConnectionAsync();
using var channel = await connection.CreateChannelAsync();

// Declare Exchange and Queue
await channel.ExchangeDeclareAsync(exchange: "feed_updates", type: ExchangeType.Fanout);

// Random queue name for fanout (exclusive)
var queueName = (await channel.QueueDeclareAsync()).QueueName;
await channel.QueueBindAsync(queue: queueName, exchange: "feed_updates", routingKey: "");

Console.WriteLine(" [*] Waiting for feed updates.");

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (model, ea) =>
{
    var body = ea.Body.ToArray();
    var message = Encoding.UTF8.GetString(body);
    
    try 
    {
        // 1. Deserialize 10 Bundles
        var bundles = JsonSerializer.Deserialize<List<List<Post>>>(message);
        
        if (bundles != null && bundles.Count > 0)
        {
            // 2. Select Bundle based on Hostname Hash
            // Simple hash logic: Sum of chars % Count
            int hash = hostname.Sum(c => c) % bundles.Count;
            var selectedBundle = bundles[hash];

            // 3. Store in Memory Cache
            memoryCache.Set("MyFeed", selectedBundle, TimeSpan.FromMinutes(10));

            Console.WriteLine($" [{hostname}] Selected Bundle #{hash} with {selectedBundle.Count} posts.");
            
            // Output first post content for verification
            if (selectedBundle.Any())
            {
                Console.WriteLine($"    -> Top Post: {selectedBundle.First().Content} (Likes: {selectedBundle.First().LikeCount})");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($" [!] Error processing message: {ex.Message}");
    }
};

await channel.BasicConsumeAsync(queue: queueName, autoAck: true, consumer: consumer);

// Keep alive
Console.ReadLine();
