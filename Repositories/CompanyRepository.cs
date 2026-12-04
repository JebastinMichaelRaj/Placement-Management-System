namespace PlacementManagement.Repositories;

public class CompanyRepository : ICompanyRepository
{
    private readonly IDbConnectionFactory _factory;
    public CompanyRepository(IDbConnectionFactory factory) => _factory = factory;

    private const string Columns =
        "c.CompanyId, c.Name, c.Industry, c.Website, c.Description, c.IsActive, c.CreatedAt, " +
        "(SELECT COUNT(*) FROM Drives d WHERE d.CompanyId = c.CompanyId) AS DriveCount";

    public async Task<PagedResult<Company>> SearchAsync(string? search, bool? isActive, int page, int pageSize)
    {
        await using var c = _factory.Create();
        var w = new List<string> { "1=1" };
        var p = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(search))
        {
            w.Add("(c.Name LIKE @Search OR c.Industry LIKE @Search)");
            p.Add("Search", DbExtensions.LikeParam(search));
        }
        if (isActive.HasValue) { w.Add("c.IsActive = @IsActive"); p.Add("IsActive", isActive.Value); }
        return await c.QueryPagedAsync<Company>(Columns, "FROM Companies c WHERE " + string.Join(" AND ", w), "c.Name", p, page, pageSize);
    }

    public async Task<List<Company>> GetAllAsync(bool activeOnly)
    {
        await using var c = _factory.Create();
        var sql = $"SELECT {Columns} FROM Companies c " + (activeOnly ? "WHERE c.IsActive = 1 " : "") + "ORDER BY c.Name";
        return (await c.QueryAsync<Company>(sql)).ToList();
    }

    public async Task<Company?> GetByIdAsync(int companyId)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleOrDefaultAsync<Company>($"SELECT {Columns} FROM Companies c WHERE c.CompanyId = @Id", new { Id = companyId });
    }

    public async Task<bool> NameExistsAsync(string name, int? excludeId)
    {
        await using var c = _factory.Create();
        return await c.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM Companies WHERE Name = @Name AND (@Exclude IS NULL OR CompanyId <> @Exclude)",
            new { Name = name, Exclude = excludeId }) > 0;
    }

    public async Task<int> CreateAsync(Company company)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleAsync<int>(@"
INSERT INTO Companies (Name, Industry, Website, Description, IsActive, CreatedAt)
OUTPUT INSERTED.CompanyId
VALUES (@Name, @Industry, @Website, @Description, @IsActive, @Now);",
            new { company.Name, company.Industry, company.Website, company.Description, company.IsActive, Now = DateTime.Now });
    }

    public async Task UpdateAsync(Company company)
    {
        await using var c = _factory.Create();
        await c.ExecuteAsync(@"
UPDATE Companies SET Name = @Name, Industry = @Industry, Website = @Website, Description = @Description, IsActive = @IsActive
WHERE CompanyId = @CompanyId;", company);
    }

    public async Task SetActiveAsync(int companyId, bool isActive)
    {
        await using var c = _factory.Create();
        await c.ExecuteAsync("UPDATE Companies SET IsActive = @IsActive WHERE CompanyId = @Id", new { Id = companyId, IsActive = isActive });
    }
}
