using REAL_ESTATE_CLEAN.Infrastructure.Storage;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

namespace REAL_ESTATE_CLEAN.Infrastructure.Middleware;

public class VirtualTourMediaMiddleware
{
    private readonly RequestDelegate _next;

    public VirtualTourMediaMiddleware(
        RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        VirtualTourMediaAccessService mediaAccess,
        IWebHostEnvironment environment)
    {
        var path =
            context.Request.Path.Value ?? "";

        var isVirtualTour = path.StartsWith(
            "/uploads/property-tours",
            StringComparison.OrdinalIgnoreCase);

        var isLegacyPanorama =
            System.Text.RegularExpressions.Regex.IsMatch(
                path,
                @"\A/uploads/properties/[^/]+/360(?:/|\z)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase |
                System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        if (!isVirtualTour && !isLegacyPanorama)
        {
            await _next(context);
            return;
        }

        context.Response.Headers["Cache-Control"] =
            "private, no-store";

        context.Response.Headers["X-Content-Type-Options"] =
            "nosniff";

        if (!HttpMethods.IsGet(context.Request.Method) &&
            !HttpMethods.IsHead(context.Request.Method))
        {
            context.Response.StatusCode = 405;
            return;
        }

        var parts = path.Split('/');

        if (parts.Length != 6 ||
            !int.TryParse(parts[3], out var propertyId) ||
            propertyId <= 0 ||
            !(isLegacyPanorama
                ? VirtualTourMediaAccessService.IsValidLegacyPanoramaPath(
                    propertyId, path)
                : VirtualTourMediaAccessService.IsValidMediaPath(
                    propertyId, path)))
        {
            context.Response.StatusCode = 404;
            return;
        }

        int? userId = null;

        var jwt = await context.AuthenticateAsync("Bearer");

        var authentication = jwt.Succeeded
            ? jwt
            : await context.AuthenticateAsync(
                "EstarelqMedia");

        if (authentication.Succeeded &&
            int.TryParse(
                authentication.Principal?.FindFirstValue(
                    ClaimTypes.NameIdentifier),
                out var authenticatedId) &&
            authenticatedId > 0)
        {
            userId = authenticatedId;
        }



        var webRoot = ProtectedMediaStorage.GetRoot(environment);

        if (string.IsNullOrWhiteSpace(webRoot))
        {
            context.Response.StatusCode = 404;
            return;
        }

        var root = Path.GetFullPath(webRoot);

        var physicalPath = Path.GetFullPath(
            Path.Combine(
                root,
                path.TrimStart('/')
                    .Replace('/', Path.DirectorySeparatorChar)));

        var rootPrefix =
            root.TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;


        if (!physicalPath.StartsWith(
                rootPrefix,
                StringComparison.Ordinal) ||
            !File.Exists(physicalPath))
        {
            context.Response.StatusCode = 404;
            return;
        }

        try
        {
            var rootDirectory = new DirectoryInfo(root);

            while (rootDirectory != null)
            {
                if ((rootDirectory.Attributes &
                     FileAttributes.ReparsePoint) != 0)
                {
                    context.Response.StatusCode = 404;
                    return;
                }

                rootDirectory = rootDirectory.Parent;
            }

            var currentPath = root;

            foreach (var segment in path.TrimStart('/').Split('/'))
            {
                currentPath = Path.Combine(
                    currentPath, segment);

                var attributes =
                    File.GetAttributes(currentPath);

                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    context.Response.StatusCode = 404;
                    return;
                }
            }
        }
        catch (IOException)
        {
            context.Response.StatusCode = 404;
            return;
        }
        catch (UnauthorizedAccessException)
        {
            context.Response.StatusCode = 404;
            return;
        }

        var allowed = isLegacyPanorama
            ? await mediaAccess.CanAccessLegacyPanoramaAsync(
                userId,
                propertyId,
                path,
                context.RequestAborted)
            : await mediaAccess.CanAccessAsync(
                userId,
                propertyId,
                path,
                context.RequestAborted);


        if (!allowed)
        {
            context.Response.StatusCode = 404;
            return;
        }

        var contentType = Path.GetExtension(physicalPath)
            .ToLowerInvariant() switch
        {
            ".jpg" => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".glb" => "model/gltf-binary",
            ".gltf" => "model/gltf+json",
            _ => null
        };

        if (contentType is null)
        {
            context.Response.StatusCode = 404;
            return;
        }

        context.Response.Headers["Cache-Control"] =
            "private, no-store";

        context.Response.Headers["X-Content-Type-Options"] =
            "nosniff";

        await Results.File(
            physicalPath,
            contentType,
            enableRangeProcessing: true
        ).ExecuteAsync(context);
    }
}
