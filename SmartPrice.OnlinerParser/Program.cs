using SmartPrice.OnlinerParser.Kafka;
using SmartPrice.OnlinerParser.Parsing;
using SmartPrice.OnlinerParser.Redis;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<RedisCacheService>();
builder.Services.AddSingleton<PriceResultProducer>();
builder.Services.AddHttpClient<OnlinerPageParser>(client =>
{
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/124.0");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json, text/html");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHostedService<ParseRequestConsumer>();

var host = builder.Build();
host.Run();
