namespace AzubiGehaltsCheck.Api.Middleware;

/// <summary>
/// Setzt die in Projektplan 5.3 geforderten Sicherheits-Header auf allen Antworten:
/// Content-Security-Policy, X-Content-Type-Options, Cache-Control und Content-Type.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    private readonly RequestDelegate _next = next;

    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["X-Permitted-Cross-Domain-Policies"] = "none";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

        // Die API selbst liefert nur JSON. Swagger UI braucht Skripte/Styles,
        // deshalb gilt dort keine strikte CSP.
        if (!context.Request.Path.StartsWithSegments("/swagger") &&
            !context.Request.Path.StartsWithSegments("/openapi"))
        {
            headers["Content-Security-Policy"] =
                "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
        }

        // API-Antworten können persönliche Daten enthalten (Profil, Ergebnisse)
        // und dürfen deshalb nicht zwischengespeichert werden.
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            headers["Pragma"] = "no-cache";
        }

        return _next(context);
    }
}

public static class SecurityHeadersExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.UseMiddleware<SecurityHeadersMiddleware>();
}
