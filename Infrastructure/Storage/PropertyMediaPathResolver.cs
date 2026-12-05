using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;

namespace REAL_ESTATE_CLEAN.Infrastructure.Storage;

public static class PropertyMediaPathResolver
{
    public static string Resolve(
        IWebHostEnvironment environment,
        int propertyId,
        string mediaType,
        string mediaUrl)
    {
        if (propertyId <= 0 ||
            string.IsNullOrWhiteSpace(mediaUrl) ||
            mediaUrl.Length > 1024)
        {
            throw new ArgumentException(
                "Geçersiz medya bilgisi.");
        }

        var pattern = mediaType switch
        {
            "Image" =>
                $@"\A/uploads/properties/(?:images/{propertyId}|{propertyId})/[A-Za-z0-9_-]+\.(?i:jpg|jpeg|png|webp)\z",

            "Video" =>
                $@"\A/uploads/properties/videos/{propertyId}/[A-Za-z0-9_-]+\.(?i:mp4|webm|mov)\z",

            "Panorama360" =>
                $@"\A/uploads/properties/{propertyId}/360/[A-Za-z0-9_-]+\.(?i:jpg|jpeg|png|webp)\z",

            _ => throw new ArgumentException(
                "Desteklenmeyen medya türü.")
        };

        if (!Regex.IsMatch(
                mediaUrl,
                pattern,
                RegexOptions.CultureInvariant))
        {
            throw new UnauthorizedAccessException(
                "Geçersiz medya dosya yolu.");
        }

        var root = Path.GetFullPath(
            mediaType == "Panorama360"
                ? ProtectedMediaStorage.GetRoot(environment)
                : PublicMediaStorage.GetRoot(environment));

        var physicalPath = Path.GetFullPath(
            Path.Combine(
                root,
                mediaUrl.TrimStart('/')
                    .Replace('/', Path.DirectorySeparatorChar)));

        var prefix = root.TrimEnd(
            Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (!physicalPath.StartsWith(
                prefix,
                StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException(
                "Medya klasörü dışına erişilemez.");
        }

        var current = new DirectoryInfo(root);

        while (current != null)
        {
            if ((current.Attributes &
                 FileAttributes.ReparsePoint) != 0)
            {
                throw new UnauthorizedAccessException(
                    "Sembolik bağlantıya izin verilmez.");
            }

            current = current.Parent;
        }

        var currentPath = root;

        foreach (var segment in mediaUrl.TrimStart('/').Split('/'))
        {
            currentPath = Path.Combine(
                currentPath, segment);

            try
            {
                var attributes = File.GetAttributes(currentPath);

                if ((attributes &
                     FileAttributes.ReparsePoint) != 0)
                {
                    throw new UnauthorizedAccessException(
                        "Sembolik bağlantıya izin verilmez.");
                }
            }
            catch (FileNotFoundException)
            {
                break;
            }
            catch (DirectoryNotFoundException)
            {
                break;
            }
        }

        return physicalPath;
    }
}
