using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using SeatBooking.Domain.Entities;

namespace SeatBooking.Server.Auth;

public static class AppClaims
{
    public const string Role = "role";
    public const string Name = "name";
}

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return int.TryParse(sub, out var id)
            ? id
            : throw new InvalidOperationException("Token has no valid user id.");
    }

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(Roles.Admin);
}
