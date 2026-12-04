namespace PlacementManagement.Models.ViewModels;

public class ListViewModel<TFilter, TItem>
{
    public TFilter Filter { get; set; } = default!;
    public PagedResult<TItem> Result { get; set; } = new();
}

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public string? Detail { get; set; }
    public int? StatusCode { get; set; }
}

public class LoginViewModel
{
    [Required, EmailAddress, Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required, StringLength(120), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [RegularExpression(PasswordRules.Pattern, ErrorMessage = PasswordRules.Message)]
    public string Password { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";

    [Required, StringLength(30), Display(Name = "Roll number")]
    public string RollNumber { get; set; } = "";

    [Required]
    public string Branch { get; set; } = "";

    [Required, Range(2020, 2100), Display(Name = "Graduation year")]
    public int? GraduationYear { get; set; }

    [Required, Range(0, 10, ErrorMessage = "CGPA must be between 0 and 10.")]
    public decimal? Cgpa { get; set; }

    [RegularExpression(@"^[0-9+\-\s]{7,15}$", ErrorMessage = "Enter a valid phone number.")]
    public string? Phone { get; set; }
}

public class CreateOfficerViewModel
{
    [Required, StringLength(120), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [RegularExpression(PasswordRules.Pattern, ErrorMessage = PasswordRules.Message)]
    public string Password { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";
}

public class StudentProfileViewModel
{
    // Read-only display fields
    [BindNever] public string FullName { get; set; } = "";
    [BindNever] public string Email { get; set; } = "";
    [BindNever] public string RollNumber { get; set; } = "";

    [Required]
    public string Branch { get; set; } = "";

    [Required, Range(2020, 2100), Display(Name = "Graduation year")]
    public int? GraduationYear { get; set; }

    [Required, Range(0, 10, ErrorMessage = "CGPA must be between 0 and 10.")]
    public decimal? Cgpa { get; set; }

    [RegularExpression(@"^[0-9+\-\s]{7,15}$", ErrorMessage = "Enter a valid phone number.")]
    public string? Phone { get; set; }

    [StringLength(500), Display(Name = "Skills (comma separated)")]
    public string? Skills { get; set; }

    [StringLength(300), Display(Name = "Resume reference (URL or file name)")]
    public string? ResumeReference { get; set; }
}

public class CompanyFormViewModel
{
    public int CompanyId { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = "";

    [StringLength(100)]
    public string? Industry { get; set; }

    [Url, StringLength(200)]
    public string? Website { get; set; }

    [StringLength(1500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

public class DriveFormViewModel : IValidatableObject
{
    public int DriveId { get; set; }

    [Required(ErrorMessage = "Select a company."), Display(Name = "Company")]
    public int? CompanyId { get; set; }

    [Required, StringLength(150), Display(Name = "Role / position")]
    public string RoleTitle { get; set; } = "";

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(150)]
    public string? Location { get; set; }

    [Range(0.1, 500), Display(Name = "Package (LPA)")]
    public decimal? PackageLpa { get; set; }

    [Required, Range(0, 10), Display(Name = "Minimum CGPA")]
    public decimal? MinCgpa { get; set; }

    [Required, Range(2020, 2100), Display(Name = "Graduation year")]
    public int? GraduationYear { get; set; }

    [Required, DataType(DataType.DateTime), Display(Name = "Drive date")]
    public DateTime? DriveDate { get; set; }

    [Required, DataType(DataType.DateTime), Display(Name = "Application deadline")]
    public DateTime? ApplicationDeadline { get; set; }

    [Display(Name = "Open for applications")]
    public bool IsOpen { get; set; } = true;

    public List<string> Branches { get; set; } = new();

    public string NormalizedBranches() =>
        Branches.Count == 0 || Branches.Any(b => b.Equals("ALL", StringComparison.OrdinalIgnoreCase))
            ? "ALL"
            : string.Join(",", Branches.Select(b => b.Trim().ToUpperInvariant()).Distinct());

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DriveDate.HasValue && ApplicationDeadline.HasValue && ApplicationDeadline > DriveDate)
            yield return new ValidationResult("Application deadline must be on or before the drive date.", new[] { nameof(ApplicationDeadline) });

        if (Branches.Count == 0)
            yield return new ValidationResult("Select at least one branch (or ALL).", new[] { nameof(Branches) });

        foreach (var b in Branches)
            if (!b.Equals("ALL", StringComparison.OrdinalIgnoreCase) && !Lookups.Branches.Contains(b.ToUpperInvariant()))
                yield return new ValidationResult($"Unknown branch '{b}'.", new[] { nameof(Branches) });
    }
}

public class PlacementRecordViewModel : IValidatableObject
{
    public int ApplicationId { get; set; }

    [Required, RegularExpression("^(Selected|Rejected)$", ErrorMessage = "Outcome must be Selected or Rejected.")]
    public string Outcome { get; set; } = ApplicationStatus.Selected;

    [Range(0.1, 1000), Display(Name = "Package offered (LPA)")]
    public decimal? PackageLpa { get; set; }

    [DataType(DataType.Date), Display(Name = "Joining date")]
    public DateTime? JoiningDate { get; set; }

    [StringLength(500)]
    public string? Remarks { get; set; }

    [BindNever] public JobApplication? Application { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Outcome == ApplicationStatus.Selected)
        {
            if (!PackageLpa.HasValue)
                yield return new ValidationResult("Package is required for a selected candidate.", new[] { nameof(PackageLpa) });
            if (!JoiningDate.HasValue)
                yield return new ValidationResult("Joining date is required for a selected candidate.", new[] { nameof(JoiningDate) });
        }
    }
}

public class FeedbackViewModel
{
    [Required]
    public int DriveId { get; set; }

    [Required, Range(1, 5, ErrorMessage = "Choose a rating from 1 to 5.")]
    public int? Rating { get; set; }

    [Required, StringLength(1000, MinimumLength = 10, ErrorMessage = "Review must be 10 to 1000 characters.")]
    public string Review { get; set; } = "";

    [BindNever] public string CompanyName { get; set; } = "";
    [BindNever] public string RoleTitle { get; set; } = "";
}

public class HomeViewModel
{
    public PublicStats Stats { get; set; } = new();
    public List<Drive> UpcomingDrives { get; set; } = new();
}

public class DriveDetailsViewModel
{
    public Drive Drive { get; set; } = new();
    public bool IsStudent { get; set; }
    public EligibilityResult? Eligibility { get; set; }
    public JobApplication? ExistingApplication { get; set; }
    public RatingSummary Rating { get; set; } = new();
    public List<Feedback> Reviews { get; set; } = new();
}

public class ApplyViewModel
{
    public Drive Drive { get; set; } = new();
    public Student Student { get; set; } = new();
    public EligibilityResult Eligibility { get; set; } = new();
    public JobApplication? Existing { get; set; }
    [StringLength(500)] public string? CoverNote { get; set; }
}

public class ApplicationDetailsViewModel
{
    public JobApplication Application { get; set; } = new();
    public List<ApplicationHistory> History { get; set; } = new();
    public PlacementRecord? Placement { get; set; }
}

public class StudentDashboardViewModel
{
    public Student Student { get; set; } = new();
    public List<StatusCount> StatusCounts { get; set; } = new();
    public List<JobApplication> RecentApplications { get; set; } = new();
    public List<Drive> EligibleDrives { get; set; } = new();
    public List<Drive> ReviewableDrives { get; set; } = new();
    public int Count(string status) => StatusCounts.FirstOrDefault(s => s.Status == status)?.Count ?? 0;
}

public class AdminDashboardViewModel
{
    public int OpenDrives { get; set; }
    public int TotalStudents { get; set; }
    public int TotalApplications { get; set; }
    public int StudentsPlaced { get; set; }
    public decimal? AveragePackage { get; set; }
    public decimal? HighestPackage { get; set; }
    public int PendingFeedback { get; set; }
    public List<StatusCount> ApplicationsByStatus { get; set; } = new();
    public List<BranchStat> BranchStats { get; set; } = new();
    public List<JobApplication> RecentApplications { get; set; } = new();
    public List<Drive> UpcomingDrives { get; set; } = new();
    public double PlacementPercent => TotalStudents == 0 ? 0 : Math.Round(StudentsPlaced * 100.0 / TotalStudents, 1);
}
