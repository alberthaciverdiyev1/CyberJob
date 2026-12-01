using CyberJob.Database;
using CyberJob.DTOs;
using CyberJob.Helpers;
using Microsoft.EntityFrameworkCore;

namespace CyberJob.Services;

public class BlogService(AppDbContext context)
{
    public async Task<List<BlogListDto>> GetAll(string lang = "az", string? search = null)
    {
        var query = context.Blogs
            .AsNoTracking()
            .Where(b => b.IsActive && b.DeletedAt == null);

        var result = await query
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new BlogListDto
            {
                Id = b.Id,
                Slug = b.Slug,
                Title = b.Title.Translate(lang),
                Description = b.Description.Translate(lang),
                Image = b.Image.ToAdminUrl(),
                ReadCount = b.ReadCount,
                CreatedAt = b.CreatedAt.ToRelativeDate(lang)
            })
            .ToListAsync();

        // Search, JSON (title/description) kolonlarinda DB tarafinda yapilamaz (PostgreSQL
        // json tipi LIKE desteklemez). Bu yuzden arama, cevrilmis metin uzerinde yapilir.
        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.ToLower();
            result = result.Where(b =>
                    (b.Title != null && b.Title.ToLower().Contains(searchLower)) ||
                    (b.Description != null && b.Description.ToLower().Contains(searchLower)))
                .ToList();
        }

        return result;
    }

    public Task<BlogDetailDto?> GetBlogById(int id, string lang = "az")
        => GetBlogDetailAsync(context.Blogs.Where(b => b.Id == id), lang);

    public Task<BlogDetailDto?> GetBySlugAsync(string slug, string lang = "az")
        => GetBlogDetailAsync(context.Blogs.Where(b => b.Slug == slug), lang);

    private async Task<BlogDetailDto?> GetBlogDetailAsync(IQueryable<Models.Blog> filter, string lang)
    {
        var blog = await filter
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.IsActive && b.DeletedAt == null);

        if (blog == null) return null;

        // Increment read count
        await context.Blogs
            .Where(b => b.Id == blog.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.ReadCount, b => b.ReadCount + 1));

        return new BlogDetailDto
        {
            Id = blog.Id,
            Slug = blog.Slug,
            Title = blog.Title.Translate(lang),
            Description = blog.Description.Translate(lang),
            Image = blog.Image.ToAdminUrl(),
            ReadCount = blog.ReadCount,
            CreatedAt = blog.CreatedAt.ToRelativeDate(lang)
        };
    }
}
