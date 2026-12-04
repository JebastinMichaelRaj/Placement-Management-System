using System.Security.Claims;

namespace PlacementManagement.Services;

public interface IAuthService
{
    Task<AuthResult> AuthenticateAsync(string email, string password);
    Task<ServiceResult> RegisterStudentAsync(RegisterViewModel model);
    Task<ServiceResult> CreateOfficerAsync(CreateOfficerViewModel model);
    Task<ClaimsPrincipal> BuildPrincipalAsync(AppUser user);
}

public class AuthService : IAuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private const string GenericLoginError = "Invalid email or password.";

    private readonly IUserRepository _users;
    private readonly IStudentRepository _students;
    private readonly IAppPasswordHasher _hasher;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IUserRepository users, IStudentRepository students, IAppPasswordHasher hasher, ILogger<AuthService> logger)
    {
        _users = users; _students = students; _hasher = hasher; _logger = logger;
    }

    public async Task<AuthResult> AuthenticateAsync(string email, string password)
    {
        var user = await _users.GetByEmailAsync(email.Trim());
        if (user == null)
        {
            _logger.LogWarning("Login failed: unknown email {Email}", email);
            return new AuthResult { Error = GenericLoginError };
        }

        if (!user.IsActive)
            return new AuthResult { Error = "This account has been deactivated. Contact the placement cell." };

        if (user.LockoutEnd.HasValue)
        {
            if (user.LockoutEnd > DateTime.Now)
                return new AuthResult { Error = $"Account locked after repeated failures. Try again after {user.LockoutEnd:HH:mm}." };
            await _users.ResetFailedLoginsAsync(user.UserId); // lockout expired
        }

        if (!_hasher.Verify(user.PasswordHash, password))
        {
            await _users.RecordFailedLoginAsync(user.UserId, MaxFailedAttempts, LockoutDuration);
            _logger.LogWarning("Login failed: bad password for user {UserId}", user.UserId);
            return new AuthResult { Error = GenericLoginError };
        }

        if (user.FailedLogins > 0) await _users.ResetFailedLoginsAsync(user.UserId);
        _logger.LogInformation("User {UserId} ({Role}) signed in", user.UserId, user.RoleName);
        return new AuthResult { User = user };
    }

    public async Task<ServiceResult> RegisterStudentAsync(RegisterViewModel model)
    {
        var email = model.Email.Trim().ToLowerInvariant();
        var roll = model.RollNumber.Trim().ToUpperInvariant();

        if (await _users.EmailExistsAsync(email)) return ServiceResult.Fail("An account with this email already exists.");
        if (await _students.RollNumberExistsAsync(roll)) return ServiceResult.Fail("This roll number is already registered.");

        var user = new AppUser
        {
            Email = email, FullName = model.FullName.Trim(), RoleName = AppRoles.Student,
            PasswordHash = _hasher.Hash(model.Password)
        };
        var student = new Student
        {
            RollNumber = roll, Branch = model.Branch.ToUpperInvariant(), GraduationYear = model.GraduationYear!.Value,
            Cgpa = model.Cgpa!.Value, Phone = model.Phone?.Trim()
        };

        try
        {
            var id = await _students.RegisterAsync(user, student);
            _logger.LogInformation("Student {StudentId} registered", id);
            return ServiceResult.Ok(id);
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            return ServiceResult.Fail("An account with this email or roll number already exists.");
        }
    }

    public async Task<ServiceResult> CreateOfficerAsync(CreateOfficerViewModel model)
    {
        var email = model.Email.Trim().ToLowerInvariant();
        if (await _users.EmailExistsAsync(email)) return ServiceResult.Fail("An account with this email already exists.");

        var id = await _users.CreateAsync(new AppUser
        {
            Email = email, FullName = model.FullName.Trim(), RoleName = AppRoles.Officer,
            PasswordHash = _hasher.Hash(model.Password)
        });
        _logger.LogInformation("Placement officer account {UserId} created", id);
        return ServiceResult.Ok(id);
    }

    public async Task<ClaimsPrincipal> BuildPrincipalAsync(AppUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.RoleName)
        };

        if (user.RoleName == AppRoles.Student)
        {
            var student = await _students.GetByUserIdAsync(user.UserId);
            if (student != null) claims.Add(new Claim(ClaimsExtensions.StudentIdClaim, student.StudentId.ToString()));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }
}
