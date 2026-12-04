namespace PlacementManagement.Models.Filters;

public abstract class PagedFilter
{
    private int _page = 1;
    private int _pageSize = 10;

    public int Page { get => _page; set => _page = Math.Max(1, value); }
    public int PageSize { get => _pageSize; set => _pageSize = Math.Clamp(value, 5, 50); }
}

public class DriveFilter : PagedFilter
{
    public string? Search { get; set; }
    public int? CompanyId { get; set; }
    public string? Branch { get; set; }
    /// <summary>Range applied to the drive's minimum-CGPA requirement.</summary>
    public decimal? CgpaFrom { get; set; }
    public decimal? CgpaTo { get; set; }
    /// <summary>Range applied to the drive date.</summary>
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    /// <summary>Open | Closed | Inactive (empty = all).</summary>
    public string? Status { get; set; }
    /// <summary>Public listing only: include closed drives.</summary>
    public bool ShowClosed { get; set; }
    /// <summary>Student listing only: restrict to drives the logged-in student is eligible for.</summary>
    public bool EligibleOnly { get; set; }
}

public class ApplicationFilter : PagedFilter
{
    public string? Search { get; set; }
    public int? CompanyId { get; set; }
    public int? DriveId { get; set; }
    public int? StudentId { get; set; }
    public string? Branch { get; set; }
    public decimal? CgpaFrom { get; set; }
    public decimal? CgpaTo { get; set; }
    public string? Status { get; set; }
    /// <summary>Range applied to the application date.</summary>
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
}

public class PlacementFilter : PagedFilter
{
    public string? Search { get; set; }
    public int? CompanyId { get; set; }
    public int? StudentId { get; set; }
    public string? Branch { get; set; }
    public decimal? CgpaFrom { get; set; }
    public decimal? CgpaTo { get; set; }
    /// <summary>Selected | Rejected</summary>
    public string? Outcome { get; set; }
    /// <summary>Range applied to the date the outcome was recorded.</summary>
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
}

public class FeedbackFilter : PagedFilter
{
    public int? CompanyId { get; set; }
    public int? StudentId { get; set; }
    public string? Status { get; set; }
}
