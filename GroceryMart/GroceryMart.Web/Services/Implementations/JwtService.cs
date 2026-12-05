using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace GroceryMart.Web.Services.Implementations;

public class JwtService : IJwtService
{
    private readonly UserManager<AppUser> _users;
    private readonly IConfiguration _config;

    public JwtService(UserManager<AppUser> users, IConfiguration config)
    {
        _users = users;
        _config = config;
    }

    public async Task<TokenPair> IssueTokensAsync(AppUser user)
    {
        var minutes = _config.GetValue("Jwt:AccessTokenExpiryMinutes", 15);
        var days = _config.GetValue("Jwt:RefreshTokenExpiryDays", 7);
        var expires = DateTime.UtcNow.AddMinutes(minutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.FullName)
        };
        foreach (var role in await _users.GetRolesAsync(user))
            claims.Add(new Claim(ClaimTypes.Role, role));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        // The refresh token is random bytes. Only its hash is stored, so a database leak
        // does not hand out usable tokens.
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        user.RefreshToken = Hash(refresh);
        // The column is "timestamp without time zone", which Npgsql only accepts with Kind=Unspecified.
        // The value is still UTC; we just drop the Kind label before saving.
        user.RefreshTokenExpiry = DateTime.SpecifyKind(DateTime.UtcNow.AddDays(days), DateTimeKind.Unspecified);
        await _users.UpdateAsync(user);

        return new TokenPair(new JwtSecurityTokenHandler().WriteToken(token), refresh, expires);
    }

    public async Task<AppUser?> FindUserByRefreshTokenAsync(string refreshToken)
    {
        var hash = Hash(refreshToken);
        var user = await _users.Users.FirstOrDefaultAsync(u => u.RefreshToken == hash);
        if (user is null || user.RefreshTokenExpiry is null || user.RefreshTokenExpiry <= DateTime.UtcNow || !user.IsActive)
            return null;
        return user;
    }

    public async Task RevokeAsync(AppUser user)
    {
        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;
        await _users.UpdateAsync(user);
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
