using Microsoft.AspNetCore.Hosting;

namespace REAL_ESTATE_CLEAN.Infrastructure.Storage;

public static class ProtectedMediaStorage
{
    public static string GetRoot(
        IWebHostEnvironment environment)
    {
        var configuredRoot =
            Environment.GetEnvironmentVariable(
                "PROTECTED_MEDIA_ROOT");

        if (!string.IsNullOrWhiteSpace(configuredRoot))
        {
            if (!Path.IsPathFullyQualified(configuredRoot))
            {
                throw new InvalidOperationException(
                    "PROTECTED_MEDIA_ROOT must be an absolute path.");
            }

            return Path.GetFullPath(configuredRoot);
        }

        return Path.GetFullPath(
            Path.Combine(
                environment.ContentRootPath,
                "App_Data",
                "ProtectedMedia"));
    }

    public static string GetPhysicalPath(
        IWebHostEnvironment environment,
        string mediaUrl)
    {
        if (string.IsNullOrWhiteSpace(mediaUrl) ||
            !mediaUrl.StartsWith(
                "/uploads/",
                StringComparison.Ordinal) ||
            mediaUrl.Contains('\\') ||
            mediaUrl.Contains('%') ||
            mediaUrl.Contains('?') ||
            mediaUrl.Contains('#'))
        {
            throw new ArgumentException(
                "Geçersiz medya yolu.");
        }

        var segments = mediaUrl.TrimStart('/').Split('/');

        if (segments.Any(x =>
            string.IsNullOrWhiteSpace(x) ||
            x == "." ||
            x == ".."))
        {
            throw new ArgumentException(
                "Geçersiz medya yolu.");
        }

        var root = GetRoot(environment);

        var physicalPath = Path.GetFullPath(
            Path.Combine(
                root,
                mediaUrl.TrimStart('/')
                    .Replace(
                        '/',
                        Path.DirectorySeparatorChar)));

        var rootPrefix =
            root.TrimEnd(Path.DirectorySeparatorChar) +
            Path.DirectorySeparatorChar;

        if (!physicalPath.StartsWith(
                rootPrefix,
                StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException(
                "Medya klasörü dışına erişilemez.");
        }

        return physicalPath;
    }
}
