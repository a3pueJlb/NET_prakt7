using System.Security.Claims;
using CarService.DAL.Entities;

namespace CarService.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(AppClaims.UserId)!);

    public static bool IsStaff(this ClaimsPrincipal user) =>
        user.IsInRole(RoleNames.Staff) || user.IsInRole(RoleNames.Admin);
}