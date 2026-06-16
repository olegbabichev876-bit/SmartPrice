using SmartPrice.VekParser.Kafka;
using SmartPrice.VekParser.Parsing;
using SmartPrice.VekParser.Redis;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<RedisCacheService>();
builder.Services.AddSingleton<PriceResultProducer>();
builder.Services.AddHttpClient<VekPageParser>(client =>
{
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/124.0");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHostedService<ParseRequestConsumer>();

var host = builder.Build();
host.Run();
