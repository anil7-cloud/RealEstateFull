using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed class LegalPdfService
{
    public byte[] Create(
        LegalAcceptance acceptance,
        PaymentOrder order)
    {
        ArgumentNullException.ThrowIfNull(acceptance);
        ArgumentNullException.ThrowIfNull(order);

        if (acceptance.PaymentOrderId != order.Id ||
            acceptance.UserId != order.UserId ||
            acceptance.UserId <= 0)
        {
            throw new InvalidOperationException(
                "Document ownership mismatch.");
        }

        if (!LegalDocumentIntegrity.Verify(
            acceptance.DocumentContent,
            acceptance.DocumentHash))
        {
            throw new InvalidOperationException(
                "Document integrity verification failed.");
        }

        var title = acceptance.DocumentType switch
        {
            "Terms" => "Kullanım Koşulları",
            "DistanceSales" => "Mesafeli Satış Sözleşmesi",
            "PreInformation" => "Ön Bilgilendirme Formu",
            _ => throw new InvalidOperationException(
                "Unsupported document type.")
        };

        var document = new Document();

        document.Info.Title = title;
        document.Info.Author = "Estarelq";
        document.Info.Subject = "Onaylanan sözleşme";

        var normal = document.Styles["Normal"]!;
        normal.Font.Name = "EstarelqSans";
        normal.Font.Size = 10;
        normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(6);

        var section = document.AddSection();

        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.TopMargin = Unit.FromCentimeter(2);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(2);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(2);
        section.PageSetup.RightMargin = Unit.FromCentimeter(2);

        var header = section.Headers.Primary.AddParagraph(
            "ESTARELQ | Sözleşme Kaydı");

        header.Format.Font.Size = 9;
        header.Format.Font.Color = Colors.DarkGray;

        var heading = section.AddParagraph(title);

        heading.Format.Font.Size = 18;
        heading.Format.Font.Bold = true;
        heading.Format.SpaceAfter = Unit.FromPoint(15);

        section.AddParagraph(
            $"Sipariş numarası: {order.OrderNumber}");

        section.AddParagraph(
            $"Belge sürümü: {acceptance.DocumentVersion}");

        section.AddParagraph(
            $"Onay tarihi (UTC): {acceptance.AcceptedAtUtc:yyyy-MM-dd HH:mm:ss}");

        section.AddParagraph(
            $"Belge SHA-256: {acceptance.DocumentHash}");

        section.AddParagraph();

        var content = acceptance.DocumentContent
            .Replace("\r\n", "\n")
            .Replace('\r', '\n');

        foreach (var line in content.Split('\n'))
        {
            section.AddParagraph(line.Replace("\t", "    "));
        }

        var footer = section.Footers.Primary.AddParagraph();

        footer.Format.Alignment = ParagraphAlignment.Center;
        footer.Format.Font.Size = 9;

        footer.AddText("Estarelq | Sayfa ");
        footer.AddPageField();
        footer.AddText(" / ");
        footer.AddNumPagesField();

        var renderer = new PdfDocumentRenderer
        {
            Document = document
        };

        renderer.RenderDocument();

        using var stream = new MemoryStream();

        renderer.PdfDocument.Save(stream, false);

        return stream.ToArray();
    }
}
