namespace SmartPrice.OnlinerParser.Parsing;

public record ParseResult(decimal Price, bool IsAvailable, string? Error = null);
