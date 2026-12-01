using CyberJob.Database;
using CyberJob.DTOs;
using CyberJob.Helpers;
using CyberJob.Models;
using Microsoft.EntityFrameworkCore;

namespace CyberJob.Services;


public class VacancyService(AppDbContext context, TranslationService translationService)
{
private static string FormatSalary(float? min, float? max, string negotiable) =>
    (min, max) switch
    {
        (null, null) => negotiable,
        (not null, null) => $"{min:0} AZN",
        (null, not null) => $"{max:0} AZN",
        (not null, not null) => $"{min:0} - {max:0} AZN"
    };

public async Task<List<VacancyListDto>> GetListAsync(VacancyFilterParams @params)
{
    @params.Page = @params.Page < 1 ? 1 : @params.Page;
    @params.Take = @params.Take < 1 ? 15 : @params.Take;

    var query = await BuildBaseQueryAsync(@params);

    if (@params.SortBy == "today")
        query = query.Where(v => v.CreatedAt.HasValue && v.CreatedAt.Value.Date == DateTime.UtcNow.Date);

    query = @params.SortBy switch
    {
        "salary_asc" => query.OrderByDescending(v => v.IsBringTop)
                             .ThenByDescending(v => v.IsPremium)
                             .ThenBy(v => v.MinSalary ?? 0),
        "salary_desc" => query.OrderByDescending(v => v.IsBringTop)
                              .ThenByDescending(v => v.IsPremium)
                              .ThenByDescending(v => v.MinSalary ?? 0),
        "oldest" => query.OrderByDescending(v => v.IsBringTop)
                         .ThenByDescending(v => v.IsPremium)
                         .ThenBy(v => v.CreatedAt),
        "newest" or "today" => query.OrderByDescending(v => v.IsBringTop)
                                    .ThenByDescending(v => v.IsPremium)
                                    .ThenByDescending(v => v.CreatedAt),
        "expire_date" => query.OrderByDescending(v => v.IsBringTop)
                              .ThenByDescending(v => v.IsPremium)
                              .ThenBy(v => v.ExpireDate),
        "views_asc" => query.OrderByDescending(v => v.IsBringTop)
                            .ThenByDescending(v => v.IsPremium)
                            .ThenBy(v => v.ViewCount),
        "views_desc" => query.OrderByDescending(v => v.IsBringTop)
                             .ThenByDescending(v => v.IsPremium)
                             .ThenByDescending(v => v.ViewCount),
        _ => query.OrderByDescending(v => v.IsBringTop)
                  .ThenByDescending(v => v.IsPremium)
                  .ThenByDescending(v => v.CreatedAt)
    };

    var vacancies = await query
        .Include(v => v.Company)
        .Include(v => v.City)
        .Include(v => v.VacancyFilters)
        // Kolleksion Include-lar JOIN-larla çoxaldığı üçün ayrı sorğularla yüklənir.
        .AsSplitQuery()
        .Skip((@params.Page - 1) * @params.Take)
        .Take(@params.Take)
        .ToListAsync();

    return vacancies.Select(v => new VacancyListDto
    {
        Id = v.Id,
        Slug = v.Slug,
        Name = v.Name.Translate(@params.Lang),
        Salary = FormatSalary(v.MinSalary, v.MaxSalary, translationService.Get("vacancy.salary.negotiable", @params.Lang)),
        ViewCount = v.ViewCount,
        CreatedAt = v.CreatedAt,
        IsPremium = v.IsPremium,
        CityName = v.City?.Name.Translate(@params.Lang),
        Company = new VacancyCompanyDto
        {
            Name = v.Company?.Name ?? "",
            Logo = v.Company?.Logo?.ToAdminUrl() ?? "/images/no-image.png",
            IsVerified = v.Company?.IsVerified ?? false
        }
    }).ToList();
}

public async Task<int> GetFilteredCountAsync(VacancyFilterParams @params)
{
    var query = await BuildBaseQueryAsync(@params);

    if (@params.SortBy == "today")
        query = query.Where(v => v.CreatedAt.HasValue && v.CreatedAt.Value.Date == DateTime.UtcNow.Date);

    return await query.CountAsync();
}

private async Task<IQueryable<Vacancy>> BuildBaseQueryAsync(VacancyFilterParams @params)
{
    var query = context.Vacancies
        .AsNoTracking()
        .Where(v => v.IsActive && v.DeletedAt == null);

    if (@params.CityId.HasValue)
        query = query.Where(v => v.CityId == @params.CityId);
    if (@params.CategoryId.HasValue)
        query = query.Where(v => v.CategoryId == @params.CategoryId);
    if (@params.IsPremium.HasValue)
        query = query.Where(v => v.IsPremium == @params.IsPremium);
    if (@params.CompanyId.HasValue)
        query = query.Where(v => v.CompanyId == @params.CompanyId);
    if (!string.IsNullOrEmpty(@params.Search))
    {
        // "name" sütunu jsonb-dir ({"az": "...", ...}); ILIKE birbaşa jsonb ilə işləmir
        // (operator does not exist: jsonb ~~* text). Buna görə mətnə çevrilərək axtarılır —
        // bütün dil variantları üzrə uyğunluq tapılır.
        var pattern = $"%{@params.Search}%";

        var matchingIds = await context.Database
            .SqlQuery<int>($"SELECT id AS \"Value\" FROM vacancies WHERE name::text ILIKE {pattern}")
            .ToListAsync();

        query = query.Where(v => matchingIds.Contains(v.Id));
    }

    if (@params.Filters != null && @params.Filters.Any())
    {
        foreach (var filter in @params.Filters)
        {
            if (!string.IsNullOrEmpty(filter.Value) && int.TryParse(filter.Key, out var filterId))
            {
                query = query.Where(v => v.VacancyFilters.Any(vf =>
                    vf.FilterId == filterId));
            }
        }
    }

    if (@params.MinSalary.HasValue)
        query = query.Where(v => v.MaxSalary >= @params.MinSalary || v.MaxSalary == null);
    if (@params.MaxSalary.HasValue)
        query = query.Where(v => v.MinSalary <= @params.MaxSalary || v.MinSalary == null);

    query = query.Where(v => v.ExpireDate >= DateTime.UtcNow);

    return query;
}

    public async Task<int> GetExpiredCountAsync()
    {
        return await context.Vacancies
            .AsNoTracking()
            .CountAsync(v => v.IsActive && v.DeletedAt == null && v.ExpireDate < DateTime.UtcNow);
    }

    public Task<VacancyDetailDto?> GetByIdAsync(int id, string lang = "az")
        => GetDetailAsync(context.Vacancies.Where(v => v.Id == id), lang);

    public Task<VacancyDetailDto?> GetBySlugAsync(string slug, string lang = "az")
        => GetDetailAsync(context.Vacancies.Where(v => v.Slug == slug), lang);

    private async Task<VacancyDetailDto?> GetDetailAsync(IQueryable<Vacancy> filter, string lang)
    {
        var vacancy = await filter
            .Include(v => v.Company)
            .Include(v => v.City)
            .Include(v => v.Category)
            .Include(v => v.VacancyFilters)
            .ThenInclude(vf => vf.Filter!)
                .ThenInclude(f => f.Parent)
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.DeletedAt == null && v.IsActive && v.ExpireDate >= DateTime.UtcNow);

        if (vacancy == null) return null;

        await context.Vacancies
            .Where(x => x.Id == vacancy.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.ViewCount, b => b.ViewCount + 1));

        return new VacancyDetailDto
        {
            Id = vacancy.Id,
            Slug = vacancy.Slug,
            Name = vacancy.Name.Translate(lang),
            Description = vacancy.Description.Translate(lang),
            Requirements = vacancy.Requirements.Translate(lang),
            Salary = FormatSalary(vacancy.MinSalary, vacancy.MaxSalary, translationService.Get("vacancy.salary.negotiable", lang)),
            MinAge = vacancy.MinAge,
            MaxAge = vacancy.MaxAge,
            Email = vacancy.Email,
            ApplicationUrl = vacancy.ApplicationUrl,
            ViewCount = vacancy.ViewCount,
            ExpireDate = vacancy.ExpireDate,
            CreatedAt = vacancy.CreatedAt ?? DateTime.MinValue,
            IsPremium = vacancy.IsPremium,
            BannerImage = !string.IsNullOrEmpty(vacancy.BannerImage)
                ? vacancy.BannerImage.ToAdminUrlWithNoImage()
                : null,
            IsBringTop = vacancy.IsBringTop,
            City = vacancy.City?.Name.Translate(lang),
            Category = vacancy.Category?.Name.Translate(lang),
            CategoryId = vacancy.CategoryId,
            Company = new CompanyDetailDto
            {
                Id = vacancy.Company?.Id ?? 0,
                Name = vacancy.Company?.Name,
                Email = vacancy.Company?.Email,
                Logo = vacancy.Company?.Logo.ToAdminUrlWithNoImage(),
                BannerImage = string.IsNullOrEmpty(vacancy.Company?.BannerImage)
                    ? null
                    : vacancy.Company.BannerImage.ToAdminUrlWithNoImage(),
                About = vacancy.Company?.About.Translate(lang),
                IsVerified = vacancy.Company?.IsVerified ?? false
            },
            Filters = vacancy.VacancyFilters.Select(vf => new FilterDetailDto
            {
                Id = vf.Filter?.Id ?? 0,
                Key = vf.Filter?.Key,
                Name = vf.Filter?.Name.Translate(lang),
                ParentName = vf.Filter?.Parent?.Name.Translate(lang)
            }).ToList()
        };
    }
}
