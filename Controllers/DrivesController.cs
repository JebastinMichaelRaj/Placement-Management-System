namespace PlacementManagement.Controllers;

/// <summary>Public/student drive browsing. Inactive drives are hidden from non-staff.</summary>
[AllowAnonymous]
public class DrivesController : Controller
{
    private readonly IDriveRepository _drives;
    private readonly IStudentRepository _students;
    private readonly IApplicationRepository _applications;
    private readonly IFeedbackRepository _feedback;
    private readonly IApplicationService _applicationService;
    private readonly ILookupService _lookups;

    public DrivesController(IDriveRepository drives, IStudentRepository students, IApplicationRepository applications,
        IFeedbackRepository feedback, IApplicationService applicationService, ILookupService lookups)
    {
        _drives = drives; _students = students; _applications = applications;
        _feedback = feedback; _applicationService = applicationService; _lookups = lookups;
    }

    public async Task<IActionResult> Index(DriveFilter filter)
    {
        if (!filter.ShowClosed) filter.Status = "Open";
        else if (filter.Status == "Inactive") filter.Status = null;

        Student? student = null;
        if (filter.EligibleOnly && User.GetStudentId() is int sid)
            student = await _students.GetByIdAsync(sid);

        var result = await _drives.SearchAsync(filter, staff: false, eligibleFor: student);
        ViewBag.Companies = await _lookups.CompaniesAsync(filter.CompanyId);
        ViewBag.Branches = _lookups.Branches(filter.Branch);
        ViewBag.IsStudent = User.IsInRole(AppRoles.Student);
        return View(new ListViewModel<DriveFilter, Drive> { Filter = filter, Result = result });
    }

    public async Task<IActionResult> Details(int id)
    {
        var drive = await _drives.GetByIdAsync(id);
        var isStaff = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Officer);
        if (drive == null || (!drive.IsActive && !isStaff)) return NotFound();

        var vm = new DriveDetailsViewModel
        {
            Drive = drive,
            Rating = await _feedback.GetRatingSummaryAsync(drive.CompanyId),
            Reviews = (await _feedback.SearchAsync(new FeedbackFilter
            {
                CompanyId = drive.CompanyId, Status = FeedbackStatus.Approved, PageSize = 5
            })).Items.ToList()
        };

        if (User.GetStudentId() is int studentId)
        {
            vm.IsStudent = true;
            var student = await _students.GetByIdAsync(studentId);
            if (student != null) vm.Eligibility = _applicationService.Evaluate(drive, student);
            vm.ExistingApplication = await _applications.GetByDriveAndStudentAsync(id, studentId);
        }
        return View(vm);
    }
}
