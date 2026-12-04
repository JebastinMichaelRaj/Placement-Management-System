namespace PlacementManagement.Models.Entities;

public class AppUser
{
    public int UserId { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public int RoleId { get; set; }
    public string RoleName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public int FailedLogins { get; set; }
    public DateTime? LockoutEnd { get; set; }
}

public class Student
{
    public int StudentId { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string RollNumber { get; set; } = "";
    public string Branch { get; set; } = "";
    public int GraduationYear { get; set; }
    public decimal Cgpa { get; set; }
    public string? Phone { get; set; }
    public string? Skills { get; set; }
    public string? ResumeReference { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class Company
{
    public int CompanyId { get; set; }
    public string Name { get; set; } = "";
    public string? Industry { get; set; }
    public string? Website { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public int DriveCount { get; set; }
}

public class Drive
{
    public int DriveId { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string? Description { get; set; }
    public string? Location { get; set; }
    public decimal? PackageLpa { get; set; }
    public decimal MinCgpa { get; set; }
    /// <summary>Comma separated branch codes (e.g. "CSE,IT") or the literal "ALL".</summary>
    public string EligibleBranches { get; set; } = "ALL";
    public int GraduationYear { get; set; }
    public DateTime DriveDate { get; set; }
    public DateTime ApplicationDeadline { get; set; }
    public bool IsOpen { get; set; }
    public bool IsActive { get; set; } = true;
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ApplicationCount { get; set; }

    public bool IsAcceptingApplications => IsActive && IsOpen && ApplicationDeadline >= DateTime.Now;
    public string StatusText => !IsActive ? "Inactive" : IsAcceptingApplications ? "Open" : "Closed";
    public string StatusBadge => StatusText switch { "Open" => "text-bg-success", "Closed" => "text-bg-secondary", _ => "text-bg-dark" };

    public IEnumerable<string> BranchList =>
        EligibleBranches.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public bool AllowsBranch(string branch) =>
        EligibleBranches.Equals("ALL", StringComparison.OrdinalIgnoreCase) ||
        BranchList.Contains(branch, StringComparer.OrdinalIgnoreCase);
}

/// <summary>An application of a student to a drive, with joined display columns.</summary>
public class JobApplication
{
    public int ApplicationId { get; set; }
    public int DriveId { get; set; }
    public int StudentId { get; set; }
    public string Status { get; set; } = ApplicationStatus.Applied;
    public DateTime AppliedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? CoverNote { get; set; }

    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public DateTime DriveDate { get; set; }
    public DateTime ApplicationDeadline { get; set; }
    public bool DriveIsOpen { get; set; }
    public bool DriveIsActive { get; set; }

    public string StudentName { get; set; } = "";
    public string RollNumber { get; set; } = "";
    public string Branch { get; set; } = "";
    public decimal Cgpa { get; set; }

    public bool CanWithdraw =>
        (Status == ApplicationStatus.Applied || Status == ApplicationStatus.Shortlisted)
        && DriveIsActive && DriveIsOpen && ApplicationDeadline >= DateTime.Now;
}

public class ApplicationHistory
{
    public int HistoryId { get; set; }
    public int ApplicationId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = "";
    public int ChangedByUserId { get; set; }
    public string ChangedByName { get; set; } = "";
    public DateTime ChangedAt { get; set; }
    public string? Note { get; set; }
}

public class PlacementRecord
{
    public int PlacementId { get; set; }
    public int ApplicationId { get; set; }
    public string Outcome { get; set; } = "";
    public decimal? PackageLpa { get; set; }
    public DateTime? JoiningDate { get; set; }
    public string? Remarks { get; set; }
    public int RecordedBy { get; set; }
    public DateTime RecordedAt { get; set; }

    public int StudentId { get; set; }
    public int DriveId { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string StudentName { get; set; } = "";
    public string RollNumber { get; set; } = "";
    public string Branch { get; set; } = "";
    public decimal Cgpa { get; set; }
}

public class Feedback
{
    public int FeedbackId { get; set; }
    public int CompanyId { get; set; }
    public int DriveId { get; set; }
    public int StudentId { get; set; }
    public int Rating { get; set; }
    public string Review { get; set; } = "";
    public string Status { get; set; } = FeedbackStatus.Pending;
    public DateTime CreatedAt { get; set; }
    public int? ModeratedBy { get; set; }
    public DateTime? ModeratedAt { get; set; }
    public string? ModerationNote { get; set; }

    public string CompanyName { get; set; } = "";
    public string RoleTitle { get; set; } = "";
    public string StudentName { get; set; } = "";
}

public class StatusCount
{
    public string Status { get; set; } = "";
    public int Count { get; set; }
}

public class BranchStat
{
    public string Branch { get; set; } = "";
    public int Students { get; set; }
    public int Placed { get; set; }
}

public class RatingSummary
{
    public double Average { get; set; }
    public int Count { get; set; }
}

public class PublicStats
{
    public int OpenDrives { get; set; }
    public int Companies { get; set; }
    public int StudentsPlaced { get; set; }
    public decimal? HighestPackage { get; set; }
    public decimal? AveragePackage { get; set; }
}
