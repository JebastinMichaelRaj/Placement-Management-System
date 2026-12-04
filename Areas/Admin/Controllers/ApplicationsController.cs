namespace PlacementManagement.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Staff)]
public class ApplicationsController : Controller
{
    private readonly IApplicationRepository _applications;
    private readonly IPlacementRepository _placements;
    private readonly IApplicationService _service;
    private readonly ILookupService _lookups;

    public ApplicationsController(IApplicationRepository applications, IPlacementRepository placements,
        IApplicationService service, ILookupService lookups)
    {
        _applications = applications; _placements = placements; _service = service; _lookups = lookups;
    }

    public async Task<IActionResult> Index(ApplicationFilter filter)
    {
        var result = await _applications.SearchAsync(filter);
        ViewBag.Companies = await _lookups.CompaniesAsync(filter.CompanyId, activeOnly: false);
        ViewBag.Branches = _lookups.Branches(filter.Branch);
        ViewBag.Statuses = _lookups.ApplicationStatuses(filter.Status);
        return View(new ListViewModel<ApplicationFilter, JobApplication> { Filter = filter, Result = result });
    }

    public async Task<IActionResult> Details(int id)
    {
        var app = await _applications.GetByIdAsync(id);
        if (app == null) return NotFound();
        return View(new ApplicationDetailsViewModel
        {
            Application = app,
            History = await _applications.GetHistoryAsync(id),
            Placement = await _placements.GetByApplicationIdAsync(id)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Shortlist(int id, string? note)
    {
        var result = await _service.ShortlistAsync(id, User.GetUserId(), note);
        if (result.Succeeded) TempData["Success"] = "Application shortlisted.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }
}
