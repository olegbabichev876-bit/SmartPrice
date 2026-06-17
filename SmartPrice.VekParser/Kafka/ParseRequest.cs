namespace SmartPrice.VekParser.Kafka;

public record ParseRequest(int ItemId, string Url, string Store);
