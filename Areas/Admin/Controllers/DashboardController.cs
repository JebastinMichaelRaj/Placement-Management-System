namespace PlacementManagement.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Staff)]
public class DashboardController : Controller
{
    private readonly IDashboardRepository _dashboard;
    private readonly IApplicationRepository _applications;
    private readonly IDriveRepository _drives;

    public DashboardController(IDashboardRepository dashboard, IApplicationRepository applications, IDriveRepository drives)
    {
        _dashboard = dashboard; _applications = applications; _drives = drives;
    }

    public async Task<IActionResult> Index()
    {
        var vm = await _dashboard.GetAdminStatsAsync();
        vm.RecentApplications = (await _applications.SearchAsync(new ApplicationFilter { PageSize = 8 })).Items.ToList();
        vm.UpcomingDrives = (await _drives.SearchAsync(new DriveFilter { Status = "Open", PageSize = 5 }, staff: true)).Items.ToList();
        return View(vm);
    }
}
