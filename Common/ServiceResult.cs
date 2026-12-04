namespace PlacementManagement.Common;

public class ServiceResult
{
    public bool Succeeded { get; private init; }
    public string? Error { get; private init; }
    public int Id { get; private init; }

    public static ServiceResult Ok(int id = 0) => new() { Succeeded = true, Id = id };
    public static ServiceResult Fail(string error) => new() { Succeeded = false, Error = error };
}

public class AuthResult
{
    public AppUser? User { get; init; }
    public string? Error { get; init; }
    public bool Succeeded => User != null;
}

public class EligibilityResult
{
    public List<string> Reasons { get; } = new();
    public bool IsEligible => Reasons.Count == 0;
}
