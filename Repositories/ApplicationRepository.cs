namespace PlacementManagement.Repositories;

public class ApplicationRepository : IApplicationRepository
{
    private readonly IDbConnectionFactory _factory;
    public ApplicationRepository(IDbConnectionFactory factory) => _factory = factory;

    private const string Columns =
        "a.ApplicationId, a.DriveId, a.StudentId, a.Status, a.AppliedAt, a.UpdatedAt, a.CoverNote, " +
        "d.CompanyId, c.Name AS CompanyName, d.RoleTitle, d.DriveDate, d.ApplicationDeadline, d.IsOpen AS DriveIsOpen, d.IsActive AS DriveIsActive, " +
        "u.FullName AS StudentName, s.RollNumber, s.Branch, s.Cgpa";

    private const string From =
        "FROM Applications a " +
        "JOIN Drives d ON d.DriveId = a.DriveId " +
        "JOIN Companies c ON c.CompanyId = d.CompanyId " +
        "JOIN Students s ON s.StudentId = a.StudentId " +
        "JOIN Users u ON u.UserId = s.UserId ";

    public async Task<JobApplication?> GetByIdAsync(int applicationId)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleOrDefaultAsync<JobApplication>($"SELECT {Columns} {From} WHERE a.ApplicationId = @Id", new { Id = applicationId });
    }

    public async Task<JobApplication?> GetByDriveAndStudentAsync(int driveId, int studentId)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleOrDefaultAsync<JobApplication>(
            $"SELECT {Columns} {From} WHERE a.DriveId = @DriveId AND a.StudentId = @StudentId", new { DriveId = driveId, StudentId = studentId });
    }

    public async Task<PagedResult<JobApplication>> SearchAsync(ApplicationFilter f)
    {
        await using var c = _factory.Create();
        var w = new List<string> { "1=1" };
        var p = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            w.Add("(u.FullName LIKE @Search OR s.RollNumber LIKE @Search OR c.Name LIKE @Search OR d.RoleTitle LIKE @Search)");
            p.Add("Search", DbExtensions.LikeParam(f.Search));
        }
        if (f.CompanyId.HasValue) { w.Add("d.CompanyId = @CompanyId"); p.Add("CompanyId", f.CompanyId.Value); }
        if (f.DriveId.HasValue) { w.Add("a.DriveId = @DriveId"); p.Add("DriveId", f.DriveId.Value); }
        if (f.StudentId.HasValue) { w.Add("a.StudentId = @StudentId"); p.Add("StudentId", f.StudentId.Value); }
        if (!string.IsNullOrWhiteSpace(f.Branch)) { w.Add("s.Branch = @Branch"); p.Add("Branch", f.Branch.Trim().ToUpperInvariant()); }
        if (f.CgpaFrom.HasValue) { w.Add("s.Cgpa >= @CgpaFrom"); p.Add("CgpaFrom", f.CgpaFrom.Value); }
        if (f.CgpaTo.HasValue) { w.Add("s.Cgpa <= @CgpaTo"); p.Add("CgpaTo", f.CgpaTo.Value); }
        if (!string.IsNullOrWhiteSpace(f.Status)) { w.Add("a.Status = @Status"); p.Add("Status", f.Status); }
        if (f.DateFrom.HasValue) { w.Add("a.AppliedAt >= @DateFrom"); p.Add("DateFrom", f.DateFrom.Value.Date); }
        if (f.DateTo.HasValue) { w.Add("a.AppliedAt < @DateToEnd"); p.Add("DateToEnd", f.DateTo.Value.Date.AddDays(1)); }

        return await c.QueryPagedAsync<JobApplication>(Columns, From + "WHERE " + string.Join(" AND ", w),
            "a.AppliedAt DESC, a.ApplicationId DESC", p, f.Page, f.PageSize);
    }

    public async Task<int> CreateAsync(JobApplication app, int userId)
    {
        await using var c = _factory.Create();
        await c.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();
        try
        {
            var now = DateTime.Now;
            var id = await c.QuerySingleAsync<int>(@"
INSERT INTO Applications (DriveId, StudentId, Status, AppliedAt, UpdatedAt, CoverNote)
OUTPUT INSERTED.ApplicationId
VALUES (@DriveId, @StudentId, 'Applied', @Now, @Now, @CoverNote);",
                new { app.DriveId, app.StudentId, app.CoverNote, Now = now }, tx);

            await c.ExecuteAsync(@"
INSERT INTO ApplicationHistory (ApplicationId, OldStatus, NewStatus, ChangedByUserId, ChangedAt, Note)
VALUES (@Id, NULL, 'Applied', @UserId, @Now, 'Application submitted');",
                new { Id = id, UserId = userId, Now = now }, tx);

            await tx.CommitAsync();
            return id;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> ChangeStatusAsync(int applicationId, string oldStatus, string newStatus, int userId, string? note)
    {
        await using var c = _factory.Create();
        await c.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();
        try
        {
            var now = DateTime.Now;
            var rows = await c.ExecuteAsync(
                "UPDATE Applications SET Status = @New, UpdatedAt = @Now WHERE ApplicationId = @Id AND Status = @Old",
                new { Id = applicationId, Old = oldStatus, New = newStatus, Now = now }, tx);

            if (rows == 0)
            {
                await tx.RollbackAsync();
                return false;
            }

            await c.ExecuteAsync(@"
INSERT INTO ApplicationHistory (ApplicationId, OldStatus, NewStatus, ChangedByUserId, ChangedAt, Note)
VALUES (@Id, @Old, @New, @UserId, @Now, @Note);",
                new { Id = applicationId, Old = oldStatus, New = newStatus, UserId = userId, Now = now, Note = note }, tx);

            await tx.CommitAsync();
            return true;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<List<ApplicationHistory>> GetHistoryAsync(int applicationId)
    {
        await using var c = _factory.Create();
        return (await c.QueryAsync<ApplicationHistory>(@"
SELECT h.HistoryId, h.ApplicationId, h.OldStatus, h.NewStatus, h.ChangedByUserId, u.FullName AS ChangedByName, h.ChangedAt, h.Note
FROM ApplicationHistory h JOIN Users u ON u.UserId = h.ChangedByUserId
WHERE h.ApplicationId = @Id ORDER BY h.ChangedAt, h.HistoryId;", new { Id = applicationId })).ToList();
    }

    public async Task<List<StatusCount>> CountByStatusAsync(int? studentId)
    {
        await using var c = _factory.Create();
        return (await c.QueryAsync<StatusCount>(
            "SELECT Status, COUNT(*) AS [Count] FROM Applications WHERE (@StudentId IS NULL OR StudentId = @StudentId) GROUP BY Status",
            new { StudentId = studentId })).ToList();
    }
}
