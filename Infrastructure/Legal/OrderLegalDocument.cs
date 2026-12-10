using System.Globalization;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public static class OrderLegalDocument
{
    public static PublishedLegalDocument? Create(
        PublishedLegalDocument? document,
        PaymentOrder order)
    {
        if (document is null ||
            order.OrderType != "Subscription" ||
            order.Quantity != 1 ||
            order.AmountMinor <= 0 ||
            order.Currency != "TRY")
            return null;

        var amount = (order.AmountMinor / 100m)
            .ToString("F2", CultureInfo.InvariantCulture);

        var content = document.Content +
            "\n\nSIPARIS BILGILERI" +
            "\nSiparis: " + order.OrderNumber +
            "\nPaket: " + order.PlanCode +
            "\nToplam tutar: " + amount + " TRY" +
            "\nAbonelik donemi: 1 ay";

        if (content.Length > 200000)
            return null;

        return new PublishedLegalDocument(
            document.Type,
            document.Version,
            content,
            LegalDocumentIntegrity.ComputeHash(content));
    }
}
