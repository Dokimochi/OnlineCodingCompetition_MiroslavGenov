namespace OnlineCodingCompetition.Web.Infrastructure;

using System.Security.Claims;
using OnlineCodingCompetition.Data.Common;

public static class ClaimsPrincipalExtensions
{
    public static string? GetUserId(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(RoleNames.Administrator);

    public static bool IsOrganizer(this ClaimsPrincipal user) =>
        user.IsInRole(RoleNames.Organizer) || user.IsInRole(RoleNames.Administrator);

    public static bool IsContestant(this ClaimsPrincipal user) => user.IsInRole(RoleNames.Contestant);
}
