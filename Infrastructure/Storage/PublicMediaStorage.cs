namespace REAL_ESTATE_CLEAN.Infrastructure.Storage;

public static class PublicMediaStorage
{
    public static string GetRoot(
        Microsoft.AspNetCore.Hosting.IWebHostEnvironment environment)
    {
        var configured =
            Environment.GetEnvironmentVariable("PUBLIC_MEDIA_ROOT");

        if (string.IsNullOrWhiteSpace(configured))
            return environment.WebRootPath;

        if (!Path.IsPathFullyQualified(configured))
            throw new InvalidOperationException(
                "PUBLIC_MEDIA_ROOT must be absolute.");

        var root = Path.GetFullPath(configured);

        Directory.CreateDirectory(root);

        return root;
    }
}
