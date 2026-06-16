using System.Text.Json;
using Confluent.Kafka;

namespace SmartPrice.OnlinerParser.Kafka;

public sealed class PriceResultProducer : IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<PriceResultProducer> _logger;

    public PriceResultProducer(IConfiguration config, ILogger<PriceResultProducer> logger)
    {
        _logger = logger;
        var cfg = new ProducerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092"
        };
        _producer = new ProducerBuilder<string, string>(cfg).Build();
    }

    public async Task PublishAsync(PriceResult result)
    {
        var json = JsonSerializer.Serialize(result);
        await _producer.ProduceAsync(KafkaTopics.PriceResults, new Message<string, string>
        {
            Key   = result.ItemId.ToString(),
            Value = json
        });
        _logger.LogDebug("Published PriceResult for item {ItemId}: {Price} BYN", result.ItemId, result.Price);
    }

    public void Dispose() => _producer.Dispose();
}
