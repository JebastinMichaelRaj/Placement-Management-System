namespace PlacementManagement.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Staff)]
public class PlacementsController : Controller
{
    private readonly IPlacementRepository _placements;
    private readonly IApplicationRepository _applications;
    private readonly IPlacementService _service;
    private readonly IStudentRepository _students;
    private readonly ILookupService _lookups;

    public PlacementsController(IPlacementRepository placements, IApplicationRepository applications,
        IPlacementService service, IStudentRepository students, ILookupService lookups)
    {
        _placements = placements; _applications = applications; _service = service; _students = students; _lookups = lookups;
    }

    /// <summary>Searchable placement history; pass studentId or companyId for per-student / per-company history.</summary>
    public async Task<IActionResult> Index(PlacementFilter filter)
    {
        var result = await _placements.SearchAsync(filter);
        ViewBag.Companies = await _lookups.CompaniesAsync(filter.CompanyId, activeOnly: false);
        ViewBag.Branches = _lookups.Branches(filter.Branch);

        if (filter.StudentId.HasValue)
        {
            var s = await _students.GetByIdAsync(filter.StudentId.Value);
            ViewBag.Heading = s == null ? null : $"Placement history: {s.FullName} ({s.RollNumber})";
        }
        else if (filter.CompanyId.HasValue)
        {
            var name = ((SelectList)ViewBag.Companies).FirstOrDefault(i => i.Value == filter.CompanyId.Value.ToString())?.Text;
            ViewBag.Heading = name == null ? null : $"Placement history: {name}";
        }
        return View(new ListViewModel<PlacementFilter, PlacementRecord> { Filter = filter, Result = result });
    }

    [HttpGet]
    public async Task<IActionResult> Record(int applicationId)
    {
        var app = await _applications.GetByIdAsync(applicationId);
        if (app == null) return NotFound();

        var existing = await _placements.GetByApplicationIdAsync(applicationId);
        var vm = new PlacementRecordViewModel
        {
            ApplicationId = applicationId,
            Application = app,
            Outcome = existing?.Outcome ?? ApplicationStatus.Selected,
            PackageLpa = existing?.PackageLpa,
            JoiningDate = existing?.JoiningDate,
            Remarks = existing?.Remarks
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Record(PlacementRecordViewModel vm)
    {
        var app = await _applications.GetByIdAsync(vm.ApplicationId);
        if (app == null) return NotFound();
        vm.Application = app;
        if (!ModelState.IsValid) return View(vm);

        var result = await _service.SaveOutcomeAsync(vm, User.GetUserId());
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Could not save the outcome.");
            return View(vm);
        }
        TempData["Success"] = "Placement outcome recorded.";
        return RedirectToAction("Details", "Applications", new { id = vm.ApplicationId });
    }
}
