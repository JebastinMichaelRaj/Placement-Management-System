using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;

namespace PlacementManagement.Controllers;

public class HomeController : Controller
{
    private readonly IDashboardRepository _dashboard;
    private readonly IDriveRepository _drives;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<HomeController> _logger;

    public HomeController(IDashboardRepository dashboard, IDriveRepository drives, IWebHostEnvironment env, ILogger<HomeController> logger)
    {
        _dashboard = dashboard; _drives = drives; _env = env; _logger = logger;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel
        {
            Stats = await _dashboard.GetPublicStatsAsync(),
            UpcomingDrives = (await _drives.SearchAsync(new DriveFilter { Status = "Open", PageSize = 6 }, staff: false)).Items.ToList()
        };
        return View(vm);
    }

    [AllowAnonymous, IgnoreAntiforgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (feature?.Error != null)
            _logger.LogError(feature.Error, "Unhandled exception for {Method} {Path}", Request.Method, feature.Path);

        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            Detail = _env.IsDevelopment() ? feature?.Error?.Message : null
        });
    }

    [AllowAnonymous, IgnoreAntiforgeryToken]
    public IActionResult StatusCodePage(int code)
    {
        Response.StatusCode = code;
        return View("StatusCode", new ErrorViewModel { StatusCode = code, RequestId = HttpContext.TraceIdentifier });
    }
}
