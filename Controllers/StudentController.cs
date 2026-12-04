namespace PlacementManagement.Controllers;

[Authorize(Roles = AppRoles.Student)]
public class StudentController : Controller
{
    private readonly IStudentRepository _students;
    private readonly IApplicationRepository _applications;
    private readonly IDriveRepository _drives;
    private readonly IPlacementRepository _placements;
    private readonly IFeedbackRepository _feedback;
    private readonly IApplicationService _applicationService;
    private readonly ILookupService _lookups;

    public StudentController(IStudentRepository students, IApplicationRepository applications, IDriveRepository drives,
        IPlacementRepository placements, IFeedbackRepository feedback, IApplicationService applicationService, ILookupService lookups)
    {
        _students = students; _applications = applications; _drives = drives; _placements = placements;
        _feedback = feedback; _applicationService = applicationService; _lookups = lookups;
    }

    private int StudentId => User.GetStudentId() ?? throw new InvalidOperationException("Student profile not found for this account.");

    public async Task<IActionResult> Dashboard()
    {
        var student = await _students.GetByIdAsync(StudentId);
        if (student == null) return NotFound();

        var vm = new StudentDashboardViewModel
        {
            Student = student,
            StatusCounts = await _applications.CountByStatusAsync(student.StudentId),
            RecentApplications = (await _applications.SearchAsync(new ApplicationFilter { StudentId = student.StudentId, PageSize = 5 })).Items.ToList(),
            EligibleDrives = (await _drives.SearchAsync(new DriveFilter { Status = "Open", EligibleOnly = true, PageSize = 5 }, false, student)).Items.ToList(),
            ReviewableDrives = await _feedback.GetReviewableDrivesAsync(student.StudentId)
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var s = await _students.GetByIdAsync(StudentId);
        if (s == null) return NotFound();
        ViewBag.Branches = _lookups.Branches(s.Branch);
        return View(ToViewModel(s));
    }

    [HttpPost]
    public async Task<IActionResult> Profile(StudentProfileViewModel model)
    {
        var s = await _students.GetByIdAsync(StudentId);
        if (s == null) return NotFound();

        if (!ModelState.IsValid)
        {
            model.FullName = s.FullName; model.Email = s.Email; model.RollNumber = s.RollNumber;
            ViewBag.Branches = _lookups.Branches(model.Branch);
            return View(model);
        }

        s.Branch = model.Branch.ToUpperInvariant();
        s.GraduationYear = model.GraduationYear!.Value;
        s.Cgpa = model.Cgpa!.Value;
        s.Phone = model.Phone?.Trim();
        s.Skills = model.Skills?.Trim();
        s.ResumeReference = model.ResumeReference?.Trim();
        await _students.UpdateProfileAsync(s);

        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> MyApplications(ApplicationFilter filter)
    {
        filter.StudentId = StudentId; // never trust a client-supplied student id
        var result = await _applications.SearchAsync(filter);
        ViewBag.Companies = await _lookups.CompaniesAsync(filter.CompanyId, activeOnly: false);
        ViewBag.Statuses = _lookups.ApplicationStatuses(filter.Status);
        return View(new ListViewModel<ApplicationFilter, JobApplication> { Filter = filter, Result = result });
    }

    public async Task<IActionResult> ApplicationDetails(int id)
    {
        var app = await _applications.GetByIdAsync(id);
        if (app == null || app.StudentId != StudentId) return NotFound();
        return View(new ApplicationDetailsViewModel
        {
            Application = app,
            History = await _applications.GetHistoryAsync(id),
            Placement = await _placements.GetByApplicationIdAsync(id)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Apply(int driveId)
    {
        var drive = await _drives.GetByIdAsync(driveId);
        var student = await _students.GetByIdAsync(StudentId);
        if (drive == null || !drive.IsActive || student == null) return NotFound();

        return View(new ApplyViewModel
        {
            Drive = drive, Student = student,
            Eligibility = _applicationService.Evaluate(drive, student),
            Existing = await _applications.GetByDriveAndStudentAsync(driveId, StudentId)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Apply(int driveId, string? coverNote)
    {
        if (coverNote?.Length > 500)
        {
            TempData["Error"] = "Cover note must be 500 characters or fewer.";
            return RedirectToAction(nameof(Apply), new { driveId });
        }

        var result = await _applicationService.ApplyAsync(driveId, StudentId, User.GetUserId(), coverNote);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Apply), new { driveId });
        }
        TempData["Success"] = "Application submitted successfully.";
        return RedirectToAction(nameof(ApplicationDetails), new { id = result.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Withdraw(int applicationId)
    {
        var result = await _applicationService.WithdrawAsync(applicationId, StudentId, User.GetUserId());
        if (result.Succeeded) TempData["Success"] = "Application withdrawn.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(MyApplications));
    }

    private static StudentProfileViewModel ToViewModel(Student s) => new()
    {
        FullName = s.FullName, Email = s.Email, RollNumber = s.RollNumber, Branch = s.Branch,
        GraduationYear = s.GraduationYear, Cgpa = s.Cgpa, Phone = s.Phone, Skills = s.Skills, ResumeReference = s.ResumeReference
    };
}
