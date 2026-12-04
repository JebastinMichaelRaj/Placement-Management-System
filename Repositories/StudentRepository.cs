namespace PlacementManagement.Repositories;

public class StudentRepository : IStudentRepository
{
    private readonly IDbConnectionFactory _factory;
    public StudentRepository(IDbConnectionFactory factory) => _factory = factory;

    private const string Select =
        "SELECT s.StudentId, s.UserId, u.FullName, u.Email, s.RollNumber, s.Branch, s.GraduationYear, s.Cgpa, s.Phone, s.Skills, s.ResumeReference, s.UpdatedAt " +
        "FROM Students s JOIN Users u ON u.UserId = s.UserId ";

    public async Task<Student?> GetByIdAsync(int studentId)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleOrDefaultAsync<Student>(Select + "WHERE s.StudentId = @Id", new { Id = studentId });
    }

    public async Task<Student?> GetByUserIdAsync(int userId)
    {
        await using var c = _factory.Create();
        return await c.QuerySingleOrDefaultAsync<Student>(Select + "WHERE s.UserId = @Id", new { Id = userId });
    }

    public async Task<bool> RollNumberExistsAsync(string rollNumber)
    {
        await using var c = _factory.Create();
        return await c.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Students WHERE RollNumber = @Roll", new { Roll = rollNumber }) > 0;
    }

    public async Task<int> RegisterAsync(AppUser user, Student student)
    {
        await using var c = _factory.Create();
        await c.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();
        try
        {
            var now = DateTime.Now;
            var userId = await c.QuerySingleAsync<int>(@"
INSERT INTO Users (Email, PasswordHash, FullName, RoleId, IsActive, CreatedAt)
OUTPUT INSERTED.UserId
VALUES (@Email, @PasswordHash, @FullName, (SELECT RoleId FROM Roles WHERE Name = 'Student'), 1, @Now);",
                new { user.Email, user.PasswordHash, user.FullName, Now = now }, tx);

            var studentId = await c.QuerySingleAsync<int>(@"
INSERT INTO Students (UserId, RollNumber, Branch, GraduationYear, Cgpa, Phone, UpdatedAt)
OUTPUT INSERTED.StudentId
VALUES (@UserId, @RollNumber, @Branch, @GraduationYear, @Cgpa, @Phone, @Now);",
                new { UserId = userId, student.RollNumber, student.Branch, student.GraduationYear, student.Cgpa, student.Phone, Now = now }, tx);

            await tx.CommitAsync();
            return studentId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateProfileAsync(Student s)
    {
        await using var c = _factory.Create();
        await c.ExecuteAsync(@"
UPDATE Students
SET Branch = @Branch, GraduationYear = @GraduationYear, Cgpa = @Cgpa, Phone = @Phone,
    Skills = @Skills, ResumeReference = @ResumeReference, UpdatedAt = @Now
WHERE StudentId = @StudentId;",
            new { s.Branch, s.GraduationYear, s.Cgpa, s.Phone, s.Skills, s.ResumeReference, s.StudentId, Now = DateTime.Now });
    }
}
