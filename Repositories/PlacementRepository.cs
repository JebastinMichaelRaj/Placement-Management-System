namespace PlacementManagement.Repositories;

public class PlacementRepository : IPlacementRepository
{
    private readonly IDbConnectionFactory _factory;
    public PlacementRepository(IDbConnectionFactory factory) => _factory = factory;

    private const string Columns =
        "p.PlacementId, p.ApplicationId, p.Outcome, p.PackageLpa, p.JoiningDate, p.Remarks, p.RecordedBy, p.RecordedAt, " +
        "a.StudentId, a.DriveId, d.CompanyId, c.Name AS CompanyName, d.RoleTitle, u.FullName AS StudentName, s.RollNumber, s.Branch, s.Cgpa";

    private const string From =
        "FROM PlacementRecords p " +
        "JOIN Applications a ON a.ApplicationId = p.ApplicationId " +
        "JOIN Drives d ON d.DriveId = a.DriveId " +
        "JOIN Companies c ON c.CompanyId = d.CompanyId " +
        "JOIN Students s ON s.StudentId = a.StudentId " +
        "JOIN Users u ON u.UserId = s.UserId ";

    public async Task<PlacementRecord?> GetByApplicationIdAsync(int applicationId)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleOrDefaultAsync<PlacementRecord>($"SELECT {Columns} {From} WHERE p.ApplicationId = @Id", new { Id = applicationId });
    }

    public async Task<PagedResult<PlacementRecord>> SearchAsync(PlacementFilter f)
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
        if (f.StudentId.HasValue) { w.Add("a.StudentId = @StudentId"); p.Add("StudentId", f.StudentId.Value); }
        if (!string.IsNullOrWhiteSpace(f.Branch)) { w.Add("s.Branch = @Branch"); p.Add("Branch", f.Branch.Trim().ToUpperInvariant()); }
        if (f.CgpaFrom.HasValue) { w.Add("s.Cgpa >= @CgpaFrom"); p.Add("CgpaFrom", f.CgpaFrom.Value); }
        if (f.CgpaTo.HasValue) { w.Add("s.Cgpa <= @CgpaTo"); p.Add("CgpaTo", f.CgpaTo.Value); }
        if (!string.IsNullOrWhiteSpace(f.Outcome)) { w.Add("p.Outcome = @Outcome"); p.Add("Outcome", f.Outcome); }
        if (f.DateFrom.HasValue) { w.Add("p.RecordedAt >= @DateFrom"); p.Add("DateFrom", f.DateFrom.Value.Date); }
        if (f.DateTo.HasValue) { w.Add("p.RecordedAt < @DateToEnd"); p.Add("DateToEnd", f.DateTo.Value.Date.AddDays(1)); }

        return await c.QueryPagedAsync<PlacementRecord>(Columns, From + "WHERE " + string.Join(" AND ", w),
            "p.RecordedAt DESC, p.PlacementId DESC", p, f.Page, f.PageSize);
    }

    public async Task SaveOutcomeAsync(PlacementRecord r, int userId)
    {
        await using var c = _factory.Create();
        await c.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();
        try
        {
            var now = DateTime.Now;
            var current = await c.QuerySingleAsync<string>(
                "SELECT Status FROM Applications WHERE ApplicationId = @Id", new { Id = r.ApplicationId }, tx);

            if (current != r.Outcome)
            {
                var rows = await c.ExecuteAsync(
                    "UPDATE Applications SET Status = @New, UpdatedAt = @Now WHERE ApplicationId = @Id AND Status = @Old",
                    new { Id = r.ApplicationId, Old = current, New = r.Outcome, Now = now }, tx);
                if (rows == 0) throw new InvalidOperationException("The application was modified by someone else. Please reload and try again.");

                await c.ExecuteAsync(@"
INSERT INTO ApplicationHistory (ApplicationId, OldStatus, NewStatus, ChangedByUserId, ChangedAt, Note)
VALUES (@Id, @Old, @New, @UserId, @Now, @Note);",
                    new { Id = r.ApplicationId, Old = current, New = r.Outcome, UserId = userId, Now = now, Note = "Outcome recorded in placement record" }, tx);
            }

            var exists = await c.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM PlacementRecords WHERE ApplicationId = @Id", new { Id = r.ApplicationId }, tx) > 0;

            if (exists)
            {
                await c.ExecuteAsync(@"
UPDATE PlacementRecords
SET Outcome = @Outcome, PackageLpa = @PackageLpa, JoiningDate = @JoiningDate, Remarks = @Remarks, RecordedBy = @UserId, RecordedAt = @Now
WHERE ApplicationId = @ApplicationId;",
                    new { r.Outcome, r.PackageLpa, r.JoiningDate, r.Remarks, r.ApplicationId, UserId = userId, Now = now }, tx);
            }
            else
            {
                await c.ExecuteAsync(@"
INSERT INTO PlacementRecords (ApplicationId, Outcome, PackageLpa, JoiningDate, Remarks, RecordedBy, RecordedAt)
VALUES (@ApplicationId, @Outcome, @PackageLpa, @JoiningDate, @Remarks, @UserId, @Now);",
                    new { r.ApplicationId, r.Outcome, r.PackageLpa, r.JoiningDate, r.Remarks, UserId = userId, Now = now }, tx);
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
