namespace SmartPrice.OnlinerParser.Kafka;

public record ParseRequest(int ItemId, string Url, string Store);
