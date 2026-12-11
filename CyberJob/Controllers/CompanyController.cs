using CyberJob.DTOs;
using CyberJob.Models;
using CyberJob.Services;
using CyberJob.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CyberJob.Controllers;

[Route("companies")]
public class CompanyController(CompanyService companyService, CityService cityService, FilterService filterService, VacancyService vacancyService, LanguageService languageService)
    : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, int page = 1, string? sort = null)
    {
        const int pageSize = 12;

        var (items, totalCount) = await companyService.GetPagedListAsync(search, page, pageSize, sort);

        ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        ViewBag.CurrentPage = page;
        ViewBag.Search = search;

        if (Request.Headers.ContainsKey("HX-Request"))
        {
            return PartialView("_CompanyContainer", items);
        }

        return View(items);
    }

    // Şirkət profilinin tək giriş nöqtəsi: əvvəlcə slug, tapılmasa rəqəmsal ID.
    // Beləliklə `/companies/deel` işləyir, köhnə `/companies/2019` linki isə
    // kanonik slug ünvanına 301 yönləndirilir. Əvvəl `{id:int}` route-u
    // rəqəmsal slug-ları (məs. təsis ili) tutub 404 verirdi.
    [HttpGet("{slug}")]
    public async Task<IActionResult> DetailsBySlug(string slug, [FromQuery] string? lang = null)
    {
        lang ??= languageService.GetCurrentLanguage();

        var company = await companyService.GetBySlugAsync(slug, lang);
        var resolvedById = false;

        if (company == null && int.TryParse(slug, out var id))
        {
            company = await companyService.GetDetailsAsync(id, lang);
            resolvedById = company != null;
        }

        if (company == null) return NotFound();

        if (resolvedById && !string.IsNullOrWhiteSpace(company.Slug))
        {
            // Kanonik ünvanda `lang` təkrar göndərilmir — dil cookie-dən oxunur.
            return RedirectToActionPermanent(nameof(DetailsBySlug), new { slug = company.Slug });
        }

        return await DetailsView(company, lang);
    }

    private async Task<IActionResult> DetailsView(CompanyDetailsDto? company, string lang)
    {
        if (company == null) return NotFound();

        CompanyDetailsVM model = new()
        {
            Company = company,
            Cities = await cityService.GetAllAsync(lang),
            Filters = await filterService.GetFilterGroupAsync(lang)
        };
        return View("Details", model);
    }

    [HttpGet("{id:int}/vacancies")]
    public async Task<IActionResult> Vacancies(int id, [FromQuery] VacancyFilterParams filterParams)
    {
        filterParams.Lang = languageService.GetCurrentLanguage();
        filterParams.CompanyId = id;

        var vacancies = await vacancyService.GetListAsync(filterParams);

        return PartialView("_VacancyListPartial", vacancies);
    }
}