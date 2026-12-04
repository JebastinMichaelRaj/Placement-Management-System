namespace PlacementManagement.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _factory;
    public UserRepository(IDbConnectionFactory factory) => _factory = factory;

    private const string Select =
        "SELECT u.UserId, u.Email, u.PasswordHash, u.FullName, u.RoleId, r.Name AS RoleName, u.IsActive, u.CreatedAt, u.FailedLogins, u.LockoutEnd " +
        "FROM Users u JOIN Roles r ON r.RoleId = u.RoleId ";

    public async Task<AppUser?> GetByEmailAsync(string email)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleOrDefaultAsync<AppUser>(Select + "WHERE u.Email = @Email", new { Email = email });
    }

    public async Task<AppUser?> GetByIdAsync(int userId)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleOrDefaultAsync<AppUser>(Select + "WHERE u.UserId = @UserId", new { UserId = userId });
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        await using var c = _factory.Create();
        return await c.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Users WHERE Email = @Email", new { Email = email }) > 0;
    }

    public async Task<int> CreateAsync(AppUser user)
    {
        await using var c = _factory.Create();
        const string sql = @"
INSERT INTO Users (Email, PasswordHash, FullName, RoleId, IsActive, CreatedAt)
OUTPUT INSERTED.UserId
VALUES (@Email, @PasswordHash, @FullName, (SELECT RoleId FROM Roles WHERE Name = @RoleName), 1, @Now);";
        return await c.QuerySingleAsync<int>(sql, new { user.Email, user.PasswordHash, user.FullName, user.RoleName, Now = DateTime.Now });
    }

    public async Task RecordFailedLoginAsync(int userId, int maxAttempts, TimeSpan lockoutDuration)
    {
        await using var c = _factory.Create();
        const string sql = @"
UPDATE Users
SET FailedLogins = FailedLogins + 1,
    LockoutEnd = CASE WHEN FailedLogins + 1 >= @Max THEN @LockoutEnd ELSE LockoutEnd END
WHERE UserId = @UserId;";
        await c.ExecuteAsync(sql, new { UserId = userId, Max = maxAttempts, LockoutEnd = DateTime.Now.Add(lockoutDuration) });
    }

    public async Task ResetFailedLoginsAsync(int userId)
    {
        await using var c = _factory.Create();
        await c.ExecuteAsync("UPDATE Users SET FailedLogins = 0, LockoutEnd = NULL WHERE UserId = @UserId", new { UserId = userId });
    }

    public async Task<PagedResult<AppUser>> SearchStaffAsync(string? search, int page, int pageSize)
    {
        await using var c = _factory.Create();
        var p = new DynamicParameters();
        var where = "WHERE r.Name IN ('Admin','PlacementOfficer')";
        if (!string.IsNullOrWhiteSpace(search))
        {
            where += " AND (u.FullName LIKE @Search OR u.Email LIKE @Search)";
            p.Add("Search", DbExtensions.LikeParam(search));
        }
        return await c.QueryPagedAsync<AppUser>(
            "u.UserId, u.Email, u.PasswordHash, u.FullName, u.RoleId, r.Name AS RoleName, u.IsActive, u.CreatedAt, u.FailedLogins, u.LockoutEnd",
            "FROM Users u JOIN Roles r ON r.RoleId = u.RoleId " + where, "r.Name, u.FullName", p, page, pageSize);
    }

    public async Task SetActiveAsync(int userId, bool isActive)
    {
        await using var c = _factory.Create();
        await c.ExecuteAsync("UPDATE Users SET IsActive = @IsActive WHERE UserId = @UserId", new { UserId = userId, IsActive = isActive });
    }
}
