using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Auth;

public sealed class EmailVerificationService
{
    private readonly AppDbContext _db;

    public EmailVerificationService(AppDbContext db)
    {
        _db = db;
    }

    internal async Task<(string Email, string Token)?> IssueAsync(
        int userId,
        CancellationToken ct = default)
    {
        if (userId <= 0)
            return null;

        var now = DateTime.UtcNow;
        var cutoff = now.AddMinutes(-5);

        var user = await _db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, ct);

        if (user is null ||
            string.IsNullOrWhiteSpace(user.Email) ||
            user.Email.Length > 254 ||
            user.Email.Any(char.IsControl) ||
            !System.Net.Mail.MailAddress.TryCreate(
                user.Email, out var address) ||
            address.Address != user.Email)
            return null;

        if (user.VerifiedEmail == user.Email &&
            user.EmailVerifiedAtUtc.HasValue)
            return null;

        var token = EmailVerificationToken.Create();
        var hash = EmailVerificationToken.Hash(token, userId, user.Email);
        var expires = now.Add(EmailVerificationToken.Lifetime);

        var updated = await _db.Users
            .Where(x =>
                x.Id == userId &&
                x.Email == user.Email &&
                (x.VerifiedEmail != x.Email ||
                 x.EmailVerifiedAtUtc == null) &&
                (x.EmailVerificationRequestedAtUtc == null ||
                 x.EmailVerificationRequestedAtUtc <= cutoff))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.EmailVerificationTokenHash, hash)
                .SetProperty(x => x.EmailVerificationExpiresAtUtc, expires)
                .SetProperty(x => x.EmailVerificationRequestedAtUtc, now),
                ct);

        return updated == 1
            ? (user.Email, token)
            : null;
    }

    public async Task<bool> ConfirmAsync(
        int userId,
        string? token,
        CancellationToken ct = default)
    {
        if (userId <= 0)
            return false;

        var user = await _db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, ct);

        if (user is null ||
            !EmailVerificationToken.Verify(
                token,
                userId,
                user.Email,
                user.EmailVerificationTokenHash,
                user.EmailVerificationExpiresAtUtc,
                DateTime.UtcNow))
            return false;

        var now = DateTime.UtcNow;

        var updated = await _db.Users
            .Where(x =>
                x.Id == userId &&
                x.Email == user.Email &&
                x.EmailVerificationTokenHash ==
                    user.EmailVerificationTokenHash &&
                x.EmailVerificationExpiresAtUtc > now)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.VerifiedEmail, user.Email)
                .SetProperty(x => x.EmailVerifiedAtUtc, now)
                .SetProperty(x => x.EmailVerificationTokenHash, (string?)null)
                .SetProperty(x => x.EmailVerificationExpiresAtUtc, (DateTime?)null),
                ct);

        return updated == 1;
    }
}
