namespace PlacementManagement.Areas.Admin.Controllers;

/// <summary>Staff account management (Admin only).</summary>
[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public class UsersController : Controller
{
    private readonly IUserRepository _users;
    private readonly IAuthService _auth;

    public UsersController(IUserRepository users, IAuthService auth)
    {
        _users = users; _auth = auth;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        ViewBag.Search = search;
        return View(await _users.SearchStaffAsync(search, Math.Max(1, page), 10));
    }

    [HttpGet]
    public IActionResult CreateOfficer() => View(new CreateOfficerViewModel());

    [HttpPost]
    public async Task<IActionResult> CreateOfficer(CreateOfficerViewModel vm)
    {
        if (ModelState.IsValid)
        {
            var result = await _auth.CreateOfficerAsync(vm);
            if (result.Succeeded)
            {
                TempData["Success"] = "Placement officer account created.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(nameof(vm.Email), result.Error ?? "Could not create the account.");
        }
        vm.Password = vm.ConfirmPassword = "";
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id, bool active)
    {
        if (id == User.GetUserId())
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Index));
        }
        await _users.SetActiveAsync(id, active);
        TempData["Success"] = active ? "Account activated." : "Account deactivated.";
        return RedirectToAction(nameof(Index));
    }
}
