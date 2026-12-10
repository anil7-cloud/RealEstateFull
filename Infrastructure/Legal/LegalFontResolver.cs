using PdfSharp.Fonts;

namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed class LegalFontResolver : IFontResolver
{
    private readonly string _fontDirectory;

    public LegalFontResolver(string fontDirectory)
    {
        _fontDirectory = fontDirectory;
    }

    public FontResolverInfo? ResolveTypeface(
        string familyName,
        bool isBold,
        bool isItalic)
    {
        if (!new[]
        {
            "EstarelqSans",
            "Courier New",
            "Arial",
            "Times New Roman",
            "Symbol"
        }.Contains(
            familyName,
            StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        var face = (isBold, isItalic) switch
        {
            (true, true) => "BoldItalic",
            (true, false) => "Bold",
            (false, true) => "Italic",
            _ => "Regular"
        };

        return new FontResolverInfo(face);
    }

    public byte[]? GetFont(string faceName)
    {
        var file = faceName switch
        {
            "Regular" => "DejaVuSans.ttf",
            "Bold" => "DejaVuSans-Bold.ttf",
            "Italic" => "DejaVuSans-Oblique.ttf",
            "BoldItalic" => "DejaVuSans-BoldOblique.ttf",
            _ => null
        };

        if (file is null)
            return null;

        var fontPath = Path.Combine(_fontDirectory, file);

        if (!File.Exists(fontPath))
        {
            throw new InvalidOperationException(
                "Required legal PDF font is missing.");
        }

        return File.ReadAllBytes(fontPath);
    }
}
