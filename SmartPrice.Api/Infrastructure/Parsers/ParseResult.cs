namespace SmartPrice.Api.Infrastructure.Parsers;

public record ParseResult(decimal Price, bool IsAvailable, string? Error = null);
