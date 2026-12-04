namespace PlacementManagement.Controllers;

public class AccountController : Controller
{
    private readonly IAuthService _auth;
    private readonly ILookupService _lookups;

    public AccountController(IAuthService auth, ILookupService lookups)
    {
        _auth = auth; _lookups = lookups;
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToHome();
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _auth.AuthenticateAsync(model.Email, model.Password);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Login failed.");
            model.Password = "";
            return View(model);
        }

        var principal = await _auth.BuildPrincipalAsync(result.User!);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = model.RememberMe });

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);
        return RedirectToHome(result.User!.RoleName);
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Register()
    {
        ViewBag.Branches = _lookups.Branches();
        return View(new RegisterViewModel { GraduationYear = DateTime.Today.Year + 1 });
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _auth.RegisterStudentAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = "Registration successful. Please sign in.";
                return RedirectToAction(nameof(Login));
            }
            ModelState.AddModelError(string.Empty, result.Error ?? "Registration failed.");
        }
        ViewBag.Branches = _lookups.Branches(model.Branch);
        model.Password = model.ConfirmPassword = "";
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home", new { area = "" });
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectToHome(string? role = null)
    {
        role ??= User.IsInRole(AppRoles.Student) ? AppRoles.Student : AppRoles.Officer;
        return role == AppRoles.Student
            ? RedirectToAction("Dashboard", "Student", new { area = "" })
            : RedirectToAction("Index", "Dashboard", new { area = "Admin" });
    }
}
