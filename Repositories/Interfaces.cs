namespace PlacementManagement.Repositories;

public interface IUserRepository
{
    Task<AppUser?> GetByEmailAsync(string email);
    Task<AppUser?> GetByIdAsync(int userId);
    Task<bool> EmailExistsAsync(string email);
    Task<int> CreateAsync(AppUser user);
    Task RecordFailedLoginAsync(int userId, int maxAttempts, TimeSpan lockoutDuration);
    Task ResetFailedLoginsAsync(int userId);
    Task<PagedResult<AppUser>> SearchStaffAsync(string? search, int page, int pageSize);
    Task SetActiveAsync(int userId, bool isActive);
}

public interface IStudentRepository
{
    Task<Student?> GetByIdAsync(int studentId);
    Task<Student?> GetByUserIdAsync(int userId);
    Task<bool> RollNumberExistsAsync(string rollNumber);
    /// <summary>Inserts the user and student rows atomically; returns the new StudentId.</summary>
    Task<int> RegisterAsync(AppUser user, Student student);
    Task UpdateProfileAsync(Student student);
}

public interface ICompanyRepository
{
    Task<PagedResult<Company>> SearchAsync(string? search, bool? isActive, int page, int pageSize);
    Task<List<Company>> GetAllAsync(bool activeOnly);
    Task<Company?> GetByIdAsync(int companyId);
    Task<bool> NameExistsAsync(string name, int? excludeId);
    Task<int> CreateAsync(Company company);
    Task UpdateAsync(Company company);
    Task SetActiveAsync(int companyId, bool isActive);
}

public interface IDriveRepository
{
    Task<PagedResult<Drive>> SearchAsync(DriveFilter filter, bool staff, Student? eligibleFor = null);
    Task<Drive?> GetByIdAsync(int driveId);
    Task<int> CreateAsync(Drive drive);
    Task UpdateAsync(Drive drive);
    Task SetOpenAsync(int driveId, bool isOpen);
    Task SetActiveAsync(int driveId, bool isActive);
}

public interface IApplicationRepository
{
    Task<JobApplication?> GetByIdAsync(int applicationId);
    Task<JobApplication?> GetByDriveAndStudentAsync(int driveId, int studentId);
    Task<PagedResult<JobApplication>> SearchAsync(ApplicationFilter filter);
    /// <summary>Creates the application and its first audit row in one transaction.</summary>
    Task<int> CreateAsync(JobApplication application, int userId);
    /// <summary>Optimistic status change + audit row. Returns false if the current status no longer equals oldStatus.</summary>
    Task<bool> ChangeStatusAsync(int applicationId, string oldStatus, string newStatus, int userId, string? note);
    Task<List<ApplicationHistory>> GetHistoryAsync(int applicationId);
    Task<List<StatusCount>> CountByStatusAsync(int? studentId);
}

public interface IPlacementRepository
{
    Task<PlacementRecord?> GetByApplicationIdAsync(int applicationId);
    Task<PagedResult<PlacementRecord>> SearchAsync(PlacementFilter filter);
    /// <summary>Upserts the record and syncs the application status (with audit row) atomically.</summary>
    Task SaveOutcomeAsync(PlacementRecord record, int userId);
}

public interface IFeedbackRepository
{
    Task<int> CreateAsync(Feedback feedback);
    Task<Feedback?> GetByIdAsync(int feedbackId);
    Task<PagedResult<Feedback>> SearchAsync(FeedbackFilter filter);
    Task<List<Drive>> GetReviewableDrivesAsync(int studentId);
    Task ModerateAsync(int feedbackId, string status, int userId, string? note);
    Task<RatingSummary> GetRatingSummaryAsync(int companyId);
}

public interface IDashboardRepository
{
    Task<AdminDashboardViewModel> GetAdminStatsAsync();
    Task<PublicStats> GetPublicStatsAsync();
}
