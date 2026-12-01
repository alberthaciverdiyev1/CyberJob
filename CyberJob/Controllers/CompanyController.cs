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

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, [FromQuery] string? lang = null)
    {
        lang ??= languageService.GetCurrentLanguage();
        return await DetailsView(await companyService.GetDetailsAsync(id, lang), lang);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> DetailsBySlug(string slug, [FromQuery] string? lang = null)
    {
        lang ??= languageService.GetCurrentLanguage();
        return await DetailsView(await companyService.GetBySlugAsync(slug, lang), lang);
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