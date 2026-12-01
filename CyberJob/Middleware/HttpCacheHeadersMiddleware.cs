namespace CyberJob.Middleware;

/// <summary>
/// HTML səhifələr üçün brauzer cache siyasəti.
/// - Tam səhifələr: qısa müddətli public cache (serverdə OutputCache əlavə qoruyur).
/// - HTMX fraqmentləri: heç vaxt cache-lənmir (filtr kombinasiyaları çoxdur).
/// Başlıqlar cavab göndərilməzdən əvvəl (OnStarting) yazılır ki, digər
/// middleware-lərin (məs. antiforgery) qoyduğu no-cache dəyərini üstələsin.
/// </summary>
public class HttpCacheHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(SetCacheHeaders, context);

        return next(context);
    }

    private static Task SetCacheHeaders(object state)
    {
        var context = (HttpContext) state;

        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            return Task.CompletedTask;
        }

        if (context.Response.StatusCode is not (StatusCodes.Status200OK or StatusCodes.Status304NotModified))
        {
            return Task.CompletedTask;
        }

        // asp-append-version ilə versiyalanmış statik fayllar (?v=<hash>) məzmunu
        // dəyişməyən URL-lərdir — uzun müddətli immutable cache təhlükəsizdir.
        if (IsVersionedStaticAsset(context.Request))
        {
            context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";

            return Task.CompletedTask;
        }

        var contentType = context.Response.ContentType ?? string.Empty;
        if (!contentType.Contains("text/html", StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        // Cookie: dil seçimi cookie-də saxlanılır — brauzer cache-i dilə görə ayrılmalıdır.
        context.Response.Headers.Append("Vary", "HX-Request, Cookie");

        context.Response.Headers.CacheControl = context.Request.Headers.ContainsKey("HX-Request")
            ? "no-store"
            : "public, max-age=60, stale-while-revalidate=300";

        return Task.CompletedTask;
    }

    private static bool IsVersionedStaticAsset(HttpRequest request)
        => (request.Path.StartsWithSegments("/css")
            || request.Path.StartsWithSegments("/js")
            || request.Path.StartsWithSegments("/images"))
            && request.Query.ContainsKey("v");
}
