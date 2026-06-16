namespace SmartPrice.VekParser.Kafka;

public record PriceResult(int ItemId, decimal Price, bool IsAvailable, DateTime ParsedAt);
