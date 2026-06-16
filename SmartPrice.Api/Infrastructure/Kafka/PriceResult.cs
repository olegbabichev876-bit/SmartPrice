namespace SmartPrice.Api.Infrastructure.Kafka;

public record PriceResult(int ItemId, decimal Price, bool IsAvailable, DateTime ParsedAt);
