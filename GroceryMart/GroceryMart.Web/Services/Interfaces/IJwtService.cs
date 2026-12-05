using GroceryMart.Web.Models.Identity;

namespace GroceryMart.Web.Services.Interfaces;

public record TokenPair(string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAtUtc);

public interface IJwtService
{
    // Builds a signed access token + a new refresh token and stores the refresh token's hash on the user.
    Task<TokenPair> IssueTokensAsync(AppUser user);

    // Finds the user that owns this refresh token if it is valid and not expired; otherwise null.
    Task<AppUser?> FindUserByRefreshTokenAsync(string refreshToken);

    // Clears the stored refresh token (logout / revoke).
    Task RevokeAsync(AppUser user);
}
