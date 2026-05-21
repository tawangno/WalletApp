using StackExchange.Redis;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Services;

public class TokenCacheService(IConnectionMultiplexer redis) : ITokenCacheService
{
    private readonly IDatabase _db = redis.GetDatabase();
    private const string Prefix = "blacklist:";

    public async Task BlacklistTokenAsync(string jti, TimeSpan ttl)
    {
        await _db.StringSetAsync($"{Prefix}{jti}", "1", ttl);
    }

    public async Task<bool> IsBlacklistedAsync(string jti)
    {
        try
        {
            return await _db.KeyExistsAsync($"{Prefix}{jti}");
        }
        catch (RedisConnectionException)
        {
            return false;
        }
    }
}
