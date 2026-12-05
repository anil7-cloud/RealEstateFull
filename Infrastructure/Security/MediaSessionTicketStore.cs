using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Memory;

namespace REAL_ESTATE_CLEAN.Infrastructure.Security;

public sealed class MediaSessionTicketStore : ITicketStore
{
    private readonly IMemoryCache _cache;

    private const string Prefix = "Estarelq.Media.Session:";

    public MediaSessionTicketStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    public Task<string> StoreAsync(
        AuthenticationTicket ticket)
    {
        var key = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        var expires = ticket.Properties.ExpiresUtc
            ?? DateTimeOffset.UtcNow.AddMinutes(30);

        if (expires <= DateTimeOffset.UtcNow)
            throw new InvalidOperationException(
                "Expired media session.");

        _cache.Set(
            Prefix + key,
            TicketSerializer.Default.Serialize(ticket),
            expires);

        return Task.FromResult(key);
    }

    public Task RenewAsync(
        string key,
        AuthenticationTicket ticket)
    {
        // Sliding expiration is disabled.
        // Never recreate a removed session.
        return Task.CompletedTask;
    }

    public Task<AuthenticationTicket?> RetrieveAsync(
        string key)
    {
        if (!_cache.TryGetValue<byte[]>(
                Prefix + key, out var data) ||
            data is null)
        {
            return Task.FromResult<AuthenticationTicket?>(null);
        }

        var ticket = TicketSerializer.Default.Deserialize(data);

        if (ticket is null ||
            ticket.Properties.ExpiresUtc is not { } expires ||
            expires <= DateTimeOffset.UtcNow)
        {
            _cache.Remove(Prefix + key);

            return Task.FromResult<AuthenticationTicket?>(null);
        }

        return Task.FromResult<AuthenticationTicket?>(ticket);
    }

    public Task RemoveAsync(string key)
    {
        _cache.Remove(Prefix + key);

        return Task.CompletedTask;
    }
}
