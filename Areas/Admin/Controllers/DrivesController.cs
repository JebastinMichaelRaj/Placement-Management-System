namespace PlacementManagement.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Staff)]
public class DrivesController : Controller
{
    private readonly IDriveRepository _drives;
    private readonly ILookupService _lookups;

    public DrivesController(IDriveRepository drives, ILookupService lookups)
    {
        _drives = drives; _lookups = lookups;
    }

    public async Task<IActionResult> Index(DriveFilter filter)
    {
        var result = await _drives.SearchAsync(filter, staff: true);
        ViewBag.Companies = await _lookups.CompaniesAsync(filter.CompanyId, activeOnly: false);
        ViewBag.Branches = _lookups.Branches(filter.Branch);
        ViewBag.Statuses = _lookups.DriveStatuses(filter.Status);
        return View(new ListViewModel<DriveFilter, Drive> { Filter = filter, Result = result });
    }

    public async Task<IActionResult> Details(int id)
    {
        var drive = await _drives.GetByIdAsync(id);
        return drive == null ? NotFound() : View(drive);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var today = DateTime.Today;
        var vm = new DriveFormViewModel
        {
            GraduationYear = today.Year + 1, MinCgpa = 6.0m, IsOpen = true,
            DriveDate = today.AddDays(14).AddHours(10),
            ApplicationDeadline = today.AddDays(7).AddHours(17),
            Branches = new List<string> { "ALL" }
        };
        await LoadLookupsAsync(vm);
        return View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(DriveFormViewModel vm)
    {
        if (!ModelState.IsValid) { await LoadLookupsAsync(vm); return View("Form", vm); }

        var id = await _drives.CreateAsync(ToEntity(vm, User.GetUserId()));
        TempData["Success"] = "Drive created.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var d = await _drives.GetByIdAsync(id);
        if (d == null) return NotFound();
        var vm = new DriveFormViewModel
        {
            DriveId = d.DriveId, CompanyId = d.CompanyId, RoleTitle = d.RoleTitle, Description = d.Description,
            Location = d.Location, PackageLpa = d.PackageLpa, MinCgpa = d.MinCgpa, GraduationYear = d.GraduationYear,
            DriveDate = d.DriveDate, ApplicationDeadline = d.ApplicationDeadline, IsOpen = d.IsOpen,
            Branches = d.BranchList.ToList()
        };
        await LoadLookupsAsync(vm);
        return View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, DriveFormViewModel vm)
    {
        vm.DriveId = id;
        if (!ModelState.IsValid) { await LoadLookupsAsync(vm); return View("Form", vm); }
        if (await _drives.GetByIdAsync(id) == null) return NotFound();

        await _drives.UpdateAsync(ToEntity(vm, User.GetUserId()));
        TempData["Success"] = "Drive updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleOpen(int id, bool open, string? returnTo)
    {
        await _drives.SetOpenAsync(id, open);
        TempData["Success"] = open ? "Drive opened for applications." : "Drive closed.";
        return returnTo == "details" ? RedirectToAction(nameof(Details), new { id }) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id, bool active, string? returnTo)
    {
        await _drives.SetActiveAsync(id, active);
        TempData["Success"] = active ? "Drive activated." : "Drive deactivated.";
        return returnTo == "details" ? RedirectToAction(nameof(Details), new { id }) : RedirectToAction(nameof(Index));
    }

    private async Task LoadLookupsAsync(DriveFormViewModel vm) =>
        ViewBag.Companies = await _lookups.CompaniesAsync(vm.CompanyId, activeOnly: true);

    private static Drive ToEntity(DriveFormViewModel vm, int userId) => new()
    {
        DriveId = vm.DriveId, CompanyId = vm.CompanyId!.Value, RoleTitle = vm.RoleTitle.Trim(),
        Description = vm.Description?.Trim(), Location = vm.Location?.Trim(), PackageLpa = vm.PackageLpa,
        MinCgpa = vm.MinCgpa!.Value, EligibleBranches = vm.NormalizedBranches(), GraduationYear = vm.GraduationYear!.Value,
        DriveDate = vm.DriveDate!.Value, ApplicationDeadline = vm.ApplicationDeadline!.Value, IsOpen = vm.IsOpen, CreatedBy = userId
    };
}
