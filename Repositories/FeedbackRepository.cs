namespace PlacementManagement.Repositories;

public class FeedbackRepository : IFeedbackRepository
{
    private readonly IDbConnectionFactory _factory;
    public FeedbackRepository(IDbConnectionFactory factory) => _factory = factory;

    private const string Columns =
        "f.FeedbackId, f.CompanyId, f.DriveId, f.StudentId, f.Rating, f.Review, f.Status, f.CreatedAt, f.ModeratedBy, f.ModeratedAt, f.ModerationNote, " +
        "c.Name AS CompanyName, d.RoleTitle, u.FullName AS StudentName";

    private const string From =
        "FROM Feedback f " +
        "JOIN Companies c ON c.CompanyId = f.CompanyId " +
        "JOIN Drives d ON d.DriveId = f.DriveId " +
        "JOIN Students s ON s.StudentId = f.StudentId " +
        "JOIN Users u ON u.UserId = s.UserId ";

    public async Task<int> CreateAsync(Feedback f)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleAsync<int>(@"
INSERT INTO Feedback (CompanyId, DriveId, StudentId, Rating, Review, Status, CreatedAt)
OUTPUT INSERTED.FeedbackId
VALUES (@CompanyId, @DriveId, @StudentId, @Rating, @Review, 'Pending', @Now);",
            new { f.CompanyId, f.DriveId, f.StudentId, f.Rating, f.Review, Now = DateTime.Now });
    }

    public async Task<Feedback?> GetByIdAsync(int feedbackId)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleOrDefaultAsync<Feedback>($"SELECT {Columns} {From} WHERE f.FeedbackId = @Id", new { Id = feedbackId });
    }

    public async Task<PagedResult<Feedback>> SearchAsync(FeedbackFilter flt)
    {
        await using var c = _factory.Create();
        var w = new List<string> { "1=1" };
        var p = new DynamicParameters();
        if (flt.CompanyId.HasValue) { w.Add("f.CompanyId = @CompanyId"); p.Add("CompanyId", flt.CompanyId.Value); }
        if (flt.StudentId.HasValue) { w.Add("f.StudentId = @StudentId"); p.Add("StudentId", flt.StudentId.Value); }
        if (!string.IsNullOrWhiteSpace(flt.Status)) { w.Add("f.Status = @Status"); p.Add("Status", flt.Status); }
        return await c.QueryPagedAsync<Feedback>(Columns, From + "WHERE " + string.Join(" AND ", w),
            "f.CreatedAt DESC, f.FeedbackId DESC", p, flt.Page, flt.PageSize);
    }

    public async Task<List<Drive>> GetReviewableDrivesAsync(int studentId)
    {
        await using var c = _factory.Create();
        // "Attended" = the student has a non-withdrawn application and the drive date has passed.
        const string sql = @"
SELECT d.DriveId, d.CompanyId, c.Name AS CompanyName, d.RoleTitle, d.DriveDate, d.ApplicationDeadline, d.IsOpen, d.IsActive,
       d.MinCgpa, d.EligibleBranches, d.GraduationYear
FROM Applications a
JOIN Drives d ON d.DriveId = a.DriveId
JOIN Companies c ON c.CompanyId = d.CompanyId
WHERE a.StudentId = @StudentId
  AND a.Status <> 'Withdrawn'
  AND d.DriveDate <= @Now
  AND NOT EXISTS (SELECT 1 FROM Feedback f WHERE f.DriveId = d.DriveId AND f.StudentId = @StudentId)
ORDER BY d.DriveDate DESC;";
        return (await c.QueryAsync<Drive>(sql, new { StudentId = studentId, Now = DateTime.Now })).ToList();
    }

    public async Task ModerateAsync(int feedbackId, string status, int userId, string? note)
    {
        await using var c = _factory.Create();
        await c.ExecuteAsync(@"
UPDATE Feedback SET Status = @Status, ModeratedBy = @UserId, ModeratedAt = @Now, ModerationNote = @Note
WHERE FeedbackId = @Id;",
            new { Id = feedbackId, Status = status, UserId = userId, Now = DateTime.Now, Note = note });
    }

    public async Task<RatingSummary> GetRatingSummaryAsync(int companyId)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleAsync<RatingSummary>(@"
SELECT ISNULL(AVG(CAST(Rating AS FLOAT)), 0) AS Average, COUNT(*) AS [Count]
FROM Feedback WHERE CompanyId = @Id AND Status = 'Approved';", new { Id = companyId });
    }
}
