using System.Text;
using System.Xml.Linq;
using CyberJob.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;

namespace CyberJob.Controllers;

/// <summary>
/// Dinamik sitemap.xml. Her istek anında aktif vakansiya, şirkət və məqalələri
/// verilənlər bazasından oxuyur; yeni məlumat avtomatik olaraq sitemap-ə düşür,
/// silinmiş / deaktiv / müddəti bitmiş qeydlər isə düşmür.
/// </summary>
public class SitemapController(AppDbContext context, IConfiguration configuration) : Controller
{
    private static readonly XNamespace SitemapNs = "http://www.sitemaps.org/schemas/sitemap/0.9";

    private static readonly (string Path, string ChangeFreq, string Priority)[] StaticPages =
    [
        ("", "daily", "1.0"),
        ("vacancies", "daily", "0.9"),
        ("companies", "weekly", "0.8"),
        ("blogs", "weekly", "0.7"),
        ("rank", "weekly", "0.6"),
        ("about", "monthly", "0.5"),
        ("services", "monthly", "0.5"),
        ("contact", "monthly", "0.4"),
        ("privacy", "yearly", "0.3"),
        ("advertise", "monthly", "0.3"),
        ("user-agreement", "yearly", "0.3")
    ];

    [HttpGet("sitemap.xml")]
    [OutputCache(NoStore = true, Duration = 0)]
    public async Task<IActionResult> Index()
    {
        var baseUrl = GetBaseUrl();
        var now = DateTime.UtcNow;
        var entries = new List<(string Loc, DateTime LastMod, string ChangeFreq, string Priority)>();

        foreach (var page in StaticPages)
        {
            var loc = page.Path.Length == 0 ? $"{baseUrl}/" : $"{baseUrl}/{page.Path}";
            entries.Add((loc, now, page.ChangeFreq, page.Priority));
        }

        // Vakansiyalar: yalnız aktiv, silinməmiş və müddəti bitməmiş.
        var vacancies = await context.Vacancies
            .AsNoTracking()
            .Where(v => v.IsActive && v.DeletedAt == null && v.ExpireDate >= now)
            .Select(v => new { v.Id, v.Slug, v.UpdatedAt, v.CreatedAt })
            .ToListAsync();

        foreach (var vacancy in vacancies)
        {
            entries.Add((
                $"{baseUrl}/vacancies/{RouteKey(vacancy.Slug, vacancy.Id)}",
                vacancy.UpdatedAt ?? vacancy.CreatedAt ?? now,
                "daily",
                "0.9"));
        }

        // Şirkətlər: yalnız aktiv və silinməmiş.
        var companies = await context.Companies
            .AsNoTracking()
            .Where(c => c.IsActive && c.DeletedAt == null)
            .Select(c => new { c.Id, c.Slug, c.UpdatedAt, c.CreatedAt })
            .ToListAsync();

        foreach (var company in companies)
        {
            entries.Add((
                $"{baseUrl}/companies/{RouteKey(company.Slug, company.Id)}",
                company.UpdatedAt ?? company.CreatedAt ?? now,
                "weekly",
                "0.7"));
        }

        // Məqalələr: yalnız aktiv və silinməmiş.
        var blogs = await context.Blogs
            .AsNoTracking()
            .Where(b => b.IsActive && b.DeletedAt == null)
            .Select(b => new { b.Id, b.Slug, b.UpdatedAt, b.CreatedAt })
            .ToListAsync();

        foreach (var blog in blogs)
        {
            entries.Add((
                $"{baseUrl}/blogs/{RouteKey(blog.Slug, blog.Id)}",
                blog.UpdatedAt ?? blog.CreatedAt ?? now,
                "monthly",
                "0.6"));
        }

        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement(SitemapNs + "urlset",
                entries.Select(entry =>
                    new XElement(SitemapNs + "url",
                        new XElement(SitemapNs + "loc", entry.Loc),
                        new XElement(SitemapNs + "lastmod", entry.LastMod.ToString("yyyy-MM-dd")),
                        new XElement(SitemapNs + "changefreq", entry.ChangeFreq),
                        new XElement(SitemapNs + "priority", entry.Priority)))));

        var xml = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" + document.ToString();

        return Content(xml, "application/xml; charset=utf-8", Encoding.UTF8);
    }

    private string GetBaseUrl()
    {
        var configured = configuration["AppSettings:SiteUrl"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured.TrimEnd('/');
        }

        return $"{Request.Scheme}://{Request.Host}{Request.PathBase}".TrimEnd('/');
    }

    private static string RouteKey(string? slug, int id)
        => string.IsNullOrEmpty(slug) ? id.ToString() : slug;
}
