namespace PlacementManagement.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Staff)]
public class CompaniesController : Controller
{
    private readonly ICompanyRepository _companies;
    public CompaniesController(ICompanyRepository companies) => _companies = companies;

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        ViewBag.Search = search;
        return View(await _companies.SearchAsync(search, null, Math.Max(1, page), 10));
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new CompanyFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CompanyFormViewModel vm)
    {
        if (await _companies.NameExistsAsync(vm.Name.Trim(), null))
            ModelState.AddModelError(nameof(vm.Name), "A company with this name already exists.");
        if (!ModelState.IsValid) return View("Form", vm);

        await _companies.CreateAsync(ToEntity(vm));
        TempData["Success"] = "Company created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _companies.GetByIdAsync(id);
        if (c == null) return NotFound();
        return View("Form", new CompanyFormViewModel
        {
            CompanyId = c.CompanyId, Name = c.Name, Industry = c.Industry, Website = c.Website,
            Description = c.Description, IsActive = c.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CompanyFormViewModel vm)
    {
        vm.CompanyId = id;
        if (await _companies.NameExistsAsync(vm.Name.Trim(), id))
            ModelState.AddModelError(nameof(vm.Name), "A company with this name already exists.");
        if (!ModelState.IsValid) return View("Form", vm);

        await _companies.UpdateAsync(ToEntity(vm));
        TempData["Success"] = "Company updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id, bool active)
    {
        await _companies.SetActiveAsync(id, active);
        TempData["Success"] = active ? "Company activated." : "Company deactivated.";
        return RedirectToAction(nameof(Index));
    }

    private static Company ToEntity(CompanyFormViewModel vm) => new()
    {
        CompanyId = vm.CompanyId, Name = vm.Name.Trim(), Industry = vm.Industry?.Trim(),
        Website = vm.Website?.Trim(), Description = vm.Description?.Trim(), IsActive = vm.IsActive
    };
}
