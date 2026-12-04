namespace PlacementManagement.Repositories;

public class DriveRepository : IDriveRepository
{
    private readonly IDbConnectionFactory _factory;
    public DriveRepository(IDbConnectionFactory factory) => _factory = factory;

    private const string Columns =
        "d.DriveId, d.CompanyId, c.Name AS CompanyName, d.RoleTitle, d.Description, d.Location, d.PackageLpa, d.MinCgpa, " +
        "d.EligibleBranches, d.GraduationYear, d.DriveDate, d.ApplicationDeadline, d.IsOpen, d.IsActive, d.CreatedBy, d.CreatedAt, " +
        "(SELECT COUNT(*) FROM Applications a WHERE a.DriveId = d.DriveId AND a.Status <> 'Withdrawn') AS ApplicationCount";

    private const string From = "FROM Drives d JOIN Companies c ON c.CompanyId = d.CompanyId ";

    private static string BranchClause(string param) =>
        $"(d.EligibleBranches = 'ALL' OR ',' + d.EligibleBranches + ',' LIKE '%,' + {param} + ',%')";

    public async Task<PagedResult<Drive>> SearchAsync(DriveFilter f, bool staff, Student? eligibleFor = null)
    {
        await using var c = _factory.Create();
        var w = new List<string> { "1=1" };
        var p = new DynamicParameters();
        p.Add("Now", DateTime.Now);

        if (!staff) w.Add("d.IsActive = 1");
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            w.Add("(c.Name LIKE @Search OR d.RoleTitle LIKE @Search OR d.Location LIKE @Search)");
            p.Add("Search", DbExtensions.LikeParam(f.Search));
        }
        if (f.CompanyId.HasValue) { w.Add("d.CompanyId = @CompanyId"); p.Add("CompanyId", f.CompanyId.Value); }
        if (!string.IsNullOrWhiteSpace(f.Branch)) { w.Add(BranchClause("@Branch")); p.Add("Branch", f.Branch.Trim().ToUpperInvariant()); }
        if (f.CgpaFrom.HasValue) { w.Add("d.MinCgpa >= @CgpaFrom"); p.Add("CgpaFrom", f.CgpaFrom.Value); }
        if (f.CgpaTo.HasValue) { w.Add("d.MinCgpa <= @CgpaTo"); p.Add("CgpaTo", f.CgpaTo.Value); }
        if (f.DateFrom.HasValue) { w.Add("d.DriveDate >= @DateFrom"); p.Add("DateFrom", f.DateFrom.Value.Date); }
        if (f.DateTo.HasValue) { w.Add("d.DriveDate < @DateToEnd"); p.Add("DateToEnd", f.DateTo.Value.Date.AddDays(1)); }

        switch (f.Status)
        {
            case "Open": w.Add("d.IsActive = 1 AND d.IsOpen = 1 AND d.ApplicationDeadline >= @Now"); break;
            case "Closed": w.Add("d.IsActive = 1 AND (d.IsOpen = 0 OR d.ApplicationDeadline < @Now)"); break;
            case "Inactive": w.Add("d.IsActive = 0"); break;
        }

        if (eligibleFor != null && f.EligibleOnly)
        {
            w.Add("d.MinCgpa <= @sCgpa AND d.GraduationYear = @sYear AND " + BranchClause("@sBranch"));
            p.Add("sCgpa", eligibleFor.Cgpa);
            p.Add("sYear", eligibleFor.GraduationYear);
            p.Add("sBranch", eligibleFor.Branch.ToUpperInvariant());
        }

        var order = f.Status == "Open" ? "d.DriveDate ASC, d.DriveId" : "d.DriveDate DESC, d.DriveId";
        return await c.QueryPagedAsync<Drive>(Columns, From + "WHERE " + string.Join(" AND ", w), order, p, f.Page, f.PageSize);
    }

    public async Task<Drive?> GetByIdAsync(int driveId)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleOrDefaultAsync<Drive>($"SELECT {Columns} {From} WHERE d.DriveId = @Id", new { Id = driveId });
    }

    public async Task<int> CreateAsync(Drive d)
    {
        await using var c = _factory.Create();
        const string sql = @"
INSERT INTO Drives (CompanyId, RoleTitle, Description, Location, PackageLpa, MinCgpa, EligibleBranches, GraduationYear,
                    DriveDate, ApplicationDeadline, IsOpen, IsActive, CreatedBy, CreatedAt)
OUTPUT INSERTED.DriveId
VALUES (@CompanyId, @RoleTitle, @Description, @Location, @PackageLpa, @MinCgpa, @EligibleBranches, @GraduationYear,
        @DriveDate, @ApplicationDeadline, @IsOpen, 1, @CreatedBy, @Now);";
        return await c.QuerySingleAsync<int>(sql, new
        {
            d.CompanyId, d.RoleTitle, d.Description, d.Location, d.PackageLpa, d.MinCgpa, d.EligibleBranches,
            d.GraduationYear, d.DriveDate, d.ApplicationDeadline, d.IsOpen, d.CreatedBy, Now = DateTime.Now
        });
    }

    public async Task UpdateAsync(Drive d)
    {
        await using var c = _factory.Create();
        const string sql = @"
UPDATE Drives
SET CompanyId = @CompanyId, RoleTitle = @RoleTitle, Description = @Description, Location = @Location,
    PackageLpa = @PackageLpa, MinCgpa = @MinCgpa, EligibleBranches = @EligibleBranches, GraduationYear = @GraduationYear,
    DriveDate = @DriveDate, ApplicationDeadline = @ApplicationDeadline, IsOpen = @IsOpen
WHERE DriveId = @DriveId;";
        await c.ExecuteAsync(sql, new
        {
            d.CompanyId, d.RoleTitle, d.Description, d.Location, d.PackageLpa, d.MinCgpa, d.EligibleBranches,
            d.GraduationYear, d.DriveDate, d.ApplicationDeadline, d.IsOpen, d.DriveId
        });
    }

    public async Task SetOpenAsync(int driveId, bool isOpen)
    {
        await using var c = _factory.Create();
        await c.ExecuteAsync("UPDATE Drives SET IsOpen = @IsOpen WHERE DriveId = @Id", new { Id = driveId, IsOpen = isOpen });
    }

    public async Task SetActiveAsync(int driveId, bool isActive)
    {
        await using var c = _factory.Create();
        // Deactivating a drive also closes it so it cannot silently re-open on re-activation.
        await c.ExecuteAsync("UPDATE Drives SET IsActive = @IsActive, IsOpen = CASE WHEN @IsActive = 0 THEN 0 ELSE IsOpen END WHERE DriveId = @Id",
            new { Id = driveId, IsActive = isActive });
    }
}
