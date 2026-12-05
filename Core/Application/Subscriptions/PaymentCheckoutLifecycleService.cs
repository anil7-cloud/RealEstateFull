using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class PaymentCheckoutLifecycleService
{
    private readonly AppDbContext _db;

    public PaymentCheckoutLifecycleService(AppDbContext db)
    {
        _db = db;
    }

    internal async Task<bool> MarkReadyAsync(
        long sessionId,
        string conversationId,
        string token,
        DateTime effectiveExpiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        if (sessionId <= 0 ||
            string.IsNullOrWhiteSpace(conversationId) ||
            conversationId.Length > 128 ||
            string.IsNullOrWhiteSpace(token) ||
            token.Length > 512)
        {
            return false;
        }

        var now = DateTime.UtcNow;

        if (effectiveExpiresAtUtc.Kind != DateTimeKind.Utc ||
            effectiveExpiresAtUtc <= now)
        {
            return false;
        }

        try
        {
            var affected = await _db.PaymentCheckoutSessions
                .Where(x =>
                    x.Id == sessionId &&
                    x.Provider == "Iyzico" &&
                    x.ConversationId == conversationId &&
                    x.Status == PaymentCheckoutStates.Initializing &&
                    x.Token == null &&
                    x.ExpiresAt > now &&
                    x.ExpiresAt >= effectiveExpiresAtUtc)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.Token, token)
                        .SetProperty(
                            x => x.ExpiresAt,
                            effectiveExpiresAtUtc)
                        .SetProperty(
                            x => x.Status,
                            PaymentCheckoutStates.Ready),
                    cancellationToken);

            return affected == 1;
        }
        catch (Microsoft.Data.Sqlite.SqliteException ex)
            when (ex.SqliteExtendedErrorCode == 2067)
        {
            await MarkReviewRequiredAsync(
                sessionId,
                conversationId,
                cancellationToken);

            return false;
        }
    }

    internal async Task<bool> MarkReviewRequiredAsync(
        long sessionId,
        string conversationId,
        CancellationToken cancellationToken = default)
    {
        if (sessionId <= 0 ||
            string.IsNullOrWhiteSpace(conversationId) ||
            conversationId.Length > 128)
        {
            return false;
        }

        var affected = await _db.PaymentCheckoutSessions
            .Where(x =>
                x.Id == sessionId &&
                x.Provider == "Iyzico" &&
                x.ConversationId == conversationId &&
                (x.Status == PaymentCheckoutStates.Initializing ||
                 x.Status == PaymentCheckoutStates.Ready))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        PaymentCheckoutStates.ReviewRequired),
                cancellationToken);

        return affected == 1;
    }

    internal async Task<bool> StoreVerifiedReviewTokenAsync(
        long sessionId,
        string conversationId,
        string token,
        CancellationToken cancellationToken = default)
    {
        if (sessionId <= 0 ||
            string.IsNullOrWhiteSpace(conversationId) ||
            conversationId.Length > 128 ||
            string.IsNullOrWhiteSpace(token) ||
            token.Length > 512 ||
            conversationId.Any(c =>
                char.IsControl(c) || c == ':') ||
            token.Any(c =>
                char.IsControl(c) ||
                char.IsWhiteSpace(c) ||
                c == ':'))
        {
            return false;
        }

        try
        {
            var affected = await _db.PaymentCheckoutSessions
                .Where(x =>
                    x.Id == sessionId &&
                    x.Provider == "Iyzico" &&
                    x.ConversationId == conversationId &&
                    x.Status == PaymentCheckoutStates.ReviewRequired &&
                    (x.Token == null || x.Token == token))
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.Token, token),
                    cancellationToken);

            return affected == 1;
        }
        catch (Microsoft.Data.Sqlite.SqliteException ex)
            when (ex.SqliteExtendedErrorCode == 2067)
        {
            return false;
        }
    }

}
