using System.Text.Json;
using Confluent.Kafka;
using SmartPrice.OnlinerParser.Parsing;
using SmartPrice.OnlinerParser.Redis;

namespace SmartPrice.OnlinerParser.Kafka;

public sealed class ParseRequestConsumer(
    IConfiguration config,
    RedisCacheService cache,
    PriceResultProducer producer,
    OnlinerPageParser parser,
    ILogger<ParseRequestConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var cfg = new ConsumerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092",
            GroupId          = "onliner-parser",
            AutoOffsetReset  = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(cfg).Build();
        consumer.Subscribe(KafkaTopics.ParseRequests);
        logger.LogInformation("OnlinerParser consumer started, listening on {Topic}", KafkaTopics.ParseRequests);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                var msg = consumer.Consume(TimeSpan.FromSeconds(1));
                if (msg is null) continue;

                var req = JsonSerializer.Deserialize<ParseRequest>(msg.Message.Value);
                if (req is null || !req.Store.Equals("onliner", StringComparison.OrdinalIgnoreCase))
                {
                    consumer.Commit(msg);
                    continue;
                }

                var processingKey = $"parse:processing:{req.ItemId}";
                var acquired = await cache.TryAcquireAsync(processingKey, TimeSpan.FromMinutes(5));
                if (!acquired)
                {
                    logger.LogDebug("Item {ItemId} already in-flight, skipping", req.ItemId);
                    consumer.Commit(msg);
                    continue;
                }

                try
                {
                    var result = await parser.ParseAsync(req.Url, ct);
                    if (result.Error is not null)
                    {
                        logger.LogWarning("Parse failed for item {ItemId}: {Error}", req.ItemId, result.Error);
                    }
                    else
                    {
                        await producer.PublishAsync(
                            new PriceResult(req.ItemId, result.Price, result.IsAvailable, DateTime.UtcNow));
                        logger.LogInformation("Parsed item {ItemId}: {Price} BYN", req.ItemId, result.Price);
                    }
                }
                finally
                {
                    await cache.RemoveAsync(processingKey);
                }

                consumer.Commit(msg);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Consumer error");
                await Task.Delay(1000, ct);
            }
        }

        consumer.Close();
    }
}
