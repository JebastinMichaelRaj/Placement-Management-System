using System.Security.Claims;

namespace PlacementManagement.Common;

public static class ClaimsExtensions
{
    public const string StudentIdClaim = "StudentId";

    public static int GetUserId(this ClaimsPrincipal principal) =>
        int.Parse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? throw new InvalidOperationException("User id claim missing."));

    public static int? GetStudentId(this ClaimsPrincipal principal) =>
        int.TryParse(principal.FindFirst(StudentIdClaim)?.Value, out var id) ? id : null;
}
