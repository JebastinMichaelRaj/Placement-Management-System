namespace PlacementManagement.Repositories;

public class DashboardRepository : IDashboardRepository
{
    private readonly IDbConnectionFactory _factory;
    public DashboardRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<AdminDashboardViewModel> GetAdminStatsAsync()
    {
        await using var c = _factory.Create();
        const string sql = @"
SELECT COUNT(*) FROM Drives WHERE IsActive = 1 AND IsOpen = 1 AND ApplicationDeadline >= @Now;
SELECT COUNT(*) FROM Students;
SELECT COUNT(*) FROM Applications;
SELECT COUNT(DISTINCT StudentId) FROM Applications WHERE Status = 'Selected';
SELECT AVG(PackageLpa) FROM PlacementRecords WHERE Outcome = 'Selected';
SELECT MAX(PackageLpa) FROM PlacementRecords WHERE Outcome = 'Selected';
SELECT COUNT(*) FROM Feedback WHERE Status = 'Pending';
SELECT Status, COUNT(*) AS [Count] FROM Applications GROUP BY Status;
SELECT Branch, COUNT(*) AS Students, SUM(IsPlaced) AS Placed
FROM (SELECT s.Branch,
             CASE WHEN EXISTS (SELECT 1 FROM Applications a WHERE a.StudentId = s.StudentId AND a.Status = 'Selected') THEN 1 ELSE 0 END AS IsPlaced
      FROM Students s) x
GROUP BY Branch ORDER BY Branch;";

        using var m = await c.QueryMultipleAsync(sql, new { Now = DateTime.Now });
        return new AdminDashboardViewModel
        {
            OpenDrives = await m.ReadSingleAsync<int>(),
            TotalStudents = await m.ReadSingleAsync<int>(),
            TotalApplications = await m.ReadSingleAsync<int>(),
            StudentsPlaced = await m.ReadSingleAsync<int>(),
            AveragePackage = await m.ReadSingleAsync<decimal?>(),
            HighestPackage = await m.ReadSingleAsync<decimal?>(),
            PendingFeedback = await m.ReadSingleAsync<int>(),
            ApplicationsByStatus = (await m.ReadAsync<StatusCount>()).ToList(),
            BranchStats = (await m.ReadAsync<BranchStat>()).ToList()
        };
    }

    public async Task<PublicStats> GetPublicStatsAsync()
    {
        await using var c = _factory.Create();
        const string sql = @"
SELECT COUNT(*) FROM Drives WHERE IsActive = 1 AND IsOpen = 1 AND ApplicationDeadline >= @Now;
SELECT COUNT(*) FROM Companies WHERE IsActive = 1;
SELECT COUNT(DISTINCT StudentId) FROM Applications WHERE Status = 'Selected';
SELECT MAX(PackageLpa) FROM PlacementRecords WHERE Outcome = 'Selected';
SELECT AVG(PackageLpa) FROM PlacementRecords WHERE Outcome = 'Selected';";

        using var m = await c.QueryMultipleAsync(sql, new { Now = DateTime.Now });
        return new PublicStats
        {
            OpenDrives = await m.ReadSingleAsync<int>(),
            Companies = await m.ReadSingleAsync<int>(),
            StudentsPlaced = await m.ReadSingleAsync<int>(),
            HighestPackage = await m.ReadSingleAsync<decimal?>(),
            AveragePackage = await m.ReadSingleAsync<decimal?>()
        };
    }
}
