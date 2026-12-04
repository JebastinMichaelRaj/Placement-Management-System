namespace PlacementManagement.Common;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Officer = "PlacementOfficer";
    public const string Student = "Student";
    /// <summary>Comma separated list used by [Authorize(Roles = ...)] for the back-office area.</summary>
    public const string Staff = "Admin,PlacementOfficer";
}

public static class ApplicationStatus
{
    public const string Applied = "Applied";
    public const string Shortlisted = "Shortlisted";
    public const string Selected = "Selected";
    public const string Rejected = "Rejected";
    public const string Withdrawn = "Withdrawn";

    public static readonly string[] All = { Applied, Shortlisted, Selected, Rejected, Withdrawn };

    /// <summary>Allowed transitions. Selected, Rejected and Withdrawn are terminal.</summary>
    public static IReadOnlyList<string> NextStates(string current) => current switch
    {
        Applied => new[] { Shortlisted, Selected, Rejected, Withdrawn },
        Shortlisted => new[] { Selected, Rejected, Withdrawn },
        _ => Array.Empty<string>()
    };

    public static bool CanTransition(string from, string to) => NextStates(from).Contains(to);

    public static string BadgeClass(string? status) => status switch
    {
        Applied => "text-bg-primary",
        Shortlisted => "text-bg-info",
        Selected => "text-bg-success",
        Rejected => "text-bg-danger",
        Withdrawn => "text-bg-secondary",
        _ => "text-bg-light"
    };
}

public static class FeedbackStatus
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public static readonly string[] All = { Pending, Approved, Rejected };
}

public static class Lookups
{
    public static readonly string[] Branches = { "CSE", "IT", "ECE", "EEE", "MECH", "CIVIL" };
    public static readonly string[] DriveStatuses = { "Open", "Closed", "Inactive" };
}

public static class PasswordRules
{
    public const string Pattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$";
    public const string Message = "Password must be at least 8 characters and contain an upper-case letter, a lower-case letter and a digit.";
}
