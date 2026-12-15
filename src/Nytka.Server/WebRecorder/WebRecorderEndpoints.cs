using System.Reflection;

namespace Nytka.Server.WebRecorder;

/// <summary>
/// The browser recorder (docs/how-to/web-recorder.md): a small installable page under <c>/record/</c> that
/// records the microphone and posts through the ordinary API. Its files are embedded in the assembly, so
/// the server stays one binary. The page itself carries no data and needs no token; every call it makes does.
/// </summary>
public static class WebRecorderEndpoints
{
    private const string ResourcePrefix = "Nytka.Server.WebRecorder.";

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.Ordinal)
    {
        [".html"] = "text/html; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".svg"] = "image/svg+xml",
        [".png"] = "image/png",
        [".webmanifest"] = "application/manifest+json",
    };

    // No third-party code, no framing, and no way to send the microphone's page anywhere but this origin.
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self'; connect-src 'self'; worker-src 'self'; "
        + "manifest-src 'self'; media-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

    public static IEndpointRouteBuilder MapWebRecorder(this IEndpointRouteBuilder app)
    {
        var assembly = typeof(WebRecorderEndpoints).Assembly;
        var assets = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .ToDictionary(name => name[ResourcePrefix.Length..], name => name, StringComparer.Ordinal);

        // One route: routing matches "/record" and "/record/" alike, so the redirect that makes the page's relative links work is decided here.
        app.MapGet("/record/{**file}", (string? file, HttpContext http) =>
                http.Request.Path.Value is "/record"
                    ? Results.Redirect("/record/", permanent: false)
                    : Serve(assembly, assets, file, http))
            .AllowAnonymous();
        return app;
    }

    private static IResult Serve(Assembly assembly, Dictionary<string, string> assets, string? file, HttpContext http)
    {
        var name = string.IsNullOrEmpty(file) ? "index.html" : file;
        if (!assets.TryGetValue(name, out var resource))
        {
            return Results.NotFound();
        }

        http.Response.Headers.ContentSecurityPolicy = ContentSecurityPolicy;
        http.Response.Headers.XContentTypeOptions = "nosniff";
        http.Response.Headers["Referrer-Policy"] = "no-referrer";
        http.Response.Headers["Permissions-Policy"] = "microphone=(self), camera=(), geolocation=()";
        http.Response.Headers.CacheControl = "no-cache";
        return Results.Stream(assembly.GetManifestResourceStream(resource)!, ContentTypes[Path.GetExtension(name)]);
    }
}
