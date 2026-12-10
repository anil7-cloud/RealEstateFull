using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed record LegalApproval(
    string DocumentType,
    string Version,
    string Hash,
    bool Accepted);

public sealed class LegalAcceptanceService
{
    private readonly AppDbContext _db;
    private readonly LegalDocumentCatalog _catalog;

    public LegalAcceptanceService(
        AppDbContext db,
        LegalDocumentCatalog catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    public async Task<bool> AcceptAllAsync(
        int userId,
        long orderId,
        LegalApproval[]? approvals,
        CancellationToken cancellationToken = default)
    {
        var required = new[]
        {
            "Terms", "DistanceSales", "PreInformation"
        };

        if (userId <= 0 ||
            orderId <= 0 ||
            approvals is null ||
            approvals.Length != 3 ||
            approvals.Any(x => x is null || !x.Accepted) ||
            !approvals.Select(x => x.DocumentType)
                .ToHashSet(StringComparer.Ordinal)
                .SetEquals(required))
            return false;

        try
        {
            await using var transaction =
                await _db.Database.BeginTransactionAsync(
                    cancellationToken);

            var order = await _db.PaymentOrders
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == orderId &&
                         x.UserId == userId,
                    cancellationToken);

            var now = DateTime.UtcNow;

            if (order is null ||
                order.Status != "Pending" ||
                order.CreatedAt > now ||
                order.ExpiresAt <= now ||
                order.OrderType != "Subscription" ||
                order.Quantity != 1 ||
                order.AmountMinor <= 0 ||
                order.Currency != "TRY")
                return false;

            var existing = await _db.LegalAcceptances
                .AsNoTracking()
                .Where(x => x.PaymentOrderId == orderId)
                .ToListAsync(cancellationToken);

            var pending = new List<LegalAcceptance>();

            foreach (var approval in approvals)
            {
                var document = OrderLegalDocument.Create(
                    _catalog.GetDocument(
                        approval.DocumentType), order);

                if (document is null ||
                    document.Version != approval.Version ||
                    !LegalDocumentIntegrity.Verify(
                        document.Content, approval.Hash))
                    return false;

                var record = existing.SingleOrDefault(
                    x => x.DocumentType == document.Type);

                if (record is not null)
                {
                    if (record.UserId != userId ||
                        record.DocumentVersion != document.Version ||
                        record.DocumentHash != document.Hash ||
                        record.DocumentContent != document.Content ||
                        record.AcceptedAtUtc < order.CreatedAt ||
                        record.AcceptedAtUtc >= order.ExpiresAt ||
                        record.AcceptedAtUtc > now)
                        return false;

                    continue;
                }

                pending.Add(new LegalAcceptance
                {
                    UserId = userId,
                    PaymentOrderId = orderId,
                    DocumentType = document.Type,
                    DocumentVersion = document.Version,
                    DocumentHash = document.Hash,
                    DocumentContent = document.Content,
                    AcceptedAtUtc = now
                });
            }

            if (DateTime.UtcNow >= order.ExpiresAt)
                return false;

            _db.LegalAcceptances.AddRange(pending);

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return true;
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();
            return false;
        }
        catch (Microsoft.Data.Sqlite.SqliteException ex)
            when (ex.SqliteErrorCode is 5 or 6 or 19)
        {
            _db.ChangeTracker.Clear();
            return false;
        }
    }
}
