using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed class LegalCheckoutGuard
{
    private readonly AppDbContext _db;
    private readonly LegalDocumentCatalog _catalog;

    public LegalCheckoutGuard(
        AppDbContext db,
        LegalDocumentCatalog catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    public async Task<bool> VerifyAsync(
        int userId,
        long orderId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0 || orderId <= 0)
            return false;

        var order = await _db.PaymentOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == orderId &&
                     x.UserId == userId,
                cancellationToken);

        var now = DateTime.UtcNow;

        if (order is null ||
            order.Status != "Pending" ||
            order.ExpiresAt <= now ||
            order.CreatedAt > now ||
            order.OrderType != "Subscription" ||
            order.Quantity != 1 ||
            order.AmountMinor <= 0 ||
            order.Currency != "TRY")
            return false;

        var records = await _db.LegalAcceptances
            .AsNoTracking()
            .Where(x => x.PaymentOrderId == orderId &&
                        x.UserId == userId)
            .ToListAsync(cancellationToken);

        foreach (var type in new[]
        {
            "Terms", "DistanceSales", "PreInformation"
        })
        {
            var document = OrderLegalDocument.Create(
                _catalog.GetDocument(type), order);

            if (document is null)
                return false;

            var matches = records
                .Where(x => x.DocumentType == type)
                .ToArray();

            if (matches.Length != 1)
                return false;

            var record = matches[0];

            if (record.DocumentVersion != document.Version ||
                record.DocumentHash != document.Hash ||
                record.DocumentContent != document.Content ||
                record.AcceptedAtUtc < order.CreatedAt ||
                record.AcceptedAtUtc >= order.ExpiresAt ||
                record.AcceptedAtUtc > now ||
                !LegalDocumentIntegrity.Verify(
                    record.DocumentContent,
                    record.DocumentHash))
                return false;
        }

        return true;
    }
}
