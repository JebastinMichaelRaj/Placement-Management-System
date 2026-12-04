namespace PlacementManagement.Services;

public interface IApplicationService
{
    EligibilityResult Evaluate(Drive drive, Student student);
    Task<ServiceResult> ApplyAsync(int driveId, int studentId, int userId, string? coverNote);
    Task<ServiceResult> WithdrawAsync(int applicationId, int studentId, int userId);
    Task<ServiceResult> ShortlistAsync(int applicationId, int userId, string? note);
}

public class ApplicationService : IApplicationService
{
    private readonly IDriveRepository _drives;
    private readonly IStudentRepository _students;
    private readonly IApplicationRepository _applications;
    private readonly ILogger<ApplicationService> _logger;

    public ApplicationService(IDriveRepository drives, IStudentRepository students, IApplicationRepository applications, ILogger<ApplicationService> logger)
    {
        _drives = drives; _students = students; _applications = applications; _logger = logger;
    }

    public EligibilityResult Evaluate(Drive drive, Student student)
    {
        var r = new EligibilityResult();
        if (!drive.IsActive) r.Reasons.Add("This drive is no longer active.");
        else if (!drive.IsOpen) r.Reasons.Add("Applications for this drive are closed.");
        else if (drive.ApplicationDeadline < DateTime.Now) r.Reasons.Add("The application deadline has passed.");

        if (student.Cgpa < drive.MinCgpa)
            r.Reasons.Add($"Minimum CGPA {drive.MinCgpa:0.00} required (your CGPA: {student.Cgpa:0.00}).");
        if (!drive.AllowsBranch(student.Branch))
            r.Reasons.Add($"Open to {string.Join(", ", drive.BranchList)} only (your branch: {student.Branch}).");
        if (drive.GraduationYear != student.GraduationYear)
            r.Reasons.Add($"Open to the {drive.GraduationYear} batch only (your batch: {student.GraduationYear}).");
        return r;
    }

    public async Task<ServiceResult> ApplyAsync(int driveId, int studentId, int userId, string? coverNote)
    {
        var drive = await _drives.GetByIdAsync(driveId);
        var student = await _students.GetByIdAsync(studentId);
        if (drive == null || student == null) return ServiceResult.Fail("Drive or student not found.");

        var eligibility = Evaluate(drive, student);
        if (!eligibility.IsEligible) return ServiceResult.Fail(string.Join(" ", eligibility.Reasons));

        var existing = await _applications.GetByDriveAndStudentAsync(driveId, studentId);
        try
        {
            if (existing != null)
            {
                if (existing.Status != ApplicationStatus.Withdrawn)
                    return ServiceResult.Fail("You have already applied to this drive.");

                // Re-apply after withdrawal while the drive is still open: revive the row; the audit trail keeps both events.
                var ok = await _applications.ChangeStatusAsync(existing.ApplicationId, ApplicationStatus.Withdrawn,
                    ApplicationStatus.Applied, userId, "Re-applied after withdrawal");
                return ok ? ServiceResult.Ok(existing.ApplicationId) : ServiceResult.Fail("Could not re-apply. Please try again.");
            }

            var id = await _applications.CreateAsync(new JobApplication
            {
                DriveId = driveId, StudentId = studentId, CoverNote = coverNote?.Trim()
            }, userId);
            _logger.LogInformation("Student {StudentId} applied to drive {DriveId} (application {ApplicationId})", studentId, driveId, id);
            return ServiceResult.Ok(id);
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            return ServiceResult.Fail("You have already applied to this drive.");
        }
    }

    public async Task<ServiceResult> WithdrawAsync(int applicationId, int studentId, int userId)
    {
        var app = await _applications.GetByIdAsync(applicationId);
        if (app == null || app.StudentId != studentId) return ServiceResult.Fail("Application not found.");
        if (!app.CanWithdraw) return ServiceResult.Fail("This application can no longer be withdrawn (drive closed or decision made).");

        var ok = await _applications.ChangeStatusAsync(applicationId, app.Status, ApplicationStatus.Withdrawn, userId, "Withdrawn by student");
        if (!ok) return ServiceResult.Fail("The application status changed meanwhile. Please reload.");
        _logger.LogInformation("Application {ApplicationId} withdrawn by student {StudentId}", applicationId, studentId);
        return ServiceResult.Ok(applicationId);
    }

    public async Task<ServiceResult> ShortlistAsync(int applicationId, int userId, string? note)
    {
        var app = await _applications.GetByIdAsync(applicationId);
        if (app == null) return ServiceResult.Fail("Application not found.");
        if (app.Status != ApplicationStatus.Applied) return ServiceResult.Fail($"Only 'Applied' applications can be shortlisted (current: {app.Status}).");

        var ok = await _applications.ChangeStatusAsync(applicationId, app.Status, ApplicationStatus.Shortlisted, userId, note?.Trim());
        return ok ? ServiceResult.Ok(applicationId) : ServiceResult.Fail("The application status changed meanwhile. Please reload.");
    }
}
