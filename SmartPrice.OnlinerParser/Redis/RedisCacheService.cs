using StackExchange.Redis;

namespace SmartPrice.OnlinerParser.Redis;

public sealed class RedisCacheService
{
    private readonly IDatabase _db;

    public RedisCacheService(IConfiguration config)
    {
        var mux = ConnectionMultiplexer.Connect(
            config["Redis:ConnectionString"] ?? "localhost:6379");
        _db = mux.GetDatabase();
    }

    public async Task<bool> TryAcquireAsync(string key, TimeSpan ttl) =>
        await _db.StringSetAsync(key, "1", ttl, When.NotExists);

    public async Task RemoveAsync(string key) =>
        await _db.KeyDeleteAsync(key);
}
