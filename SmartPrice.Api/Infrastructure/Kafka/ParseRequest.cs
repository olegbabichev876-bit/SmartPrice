namespace SmartPrice.Api.Infrastructure.Kafka;

public record ParseRequest(int ItemId, string Url, string Store);
