using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GroceryMart.Web.Controllers.Api;

// Token endpoints for API clients. Browser pages keep using the cookie (AccountController).
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<AppUser> _users;
    private readonly SignInManager<AppUser> _signIn;
    private readonly IJwtService _jwt;

    public AuthController(UserManager<AppUser> users, SignInManager<AppUser> signIn, IJwtService jwt)
    {
        _users = users;
        _signIn = signIn;
        _jwt = jwt;
    }

    public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);
    public record RefreshRequest([Required] string RefreshToken);

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive) return Unauthorized(new { error = "Invalid email or password." });

        // CheckPasswordSignIn verifies the password and counts failures for lockout, without setting a cookie.
        var result = await _signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut) return StatusCode(StatusCodes.Status423Locked, new { error = "Account locked. Try again later." });
        if (!result.Succeeded) return Unauthorized(new { error = "Invalid email or password." });

        return Ok(await _jwt.IssueTokensAsync(user));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest request)
    {
        var user = await _jwt.FindUserByRefreshTokenAsync(request.RefreshToken);
        if (user is null) return Unauthorized(new { error = "Invalid or expired refresh token." });

        // Rotation: issuing a new pair overwrites the stored hash, so the old refresh token stops working.
        return Ok(await _jwt.IssueTokensAsync(user));
    }

    [HttpPost("logout")]
    [Authorize(AuthenticationSchemes = "Bearer")]
    public async Task<IActionResult> Logout()
    {
        var user = await _users.FindByIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (user is not null) await _jwt.RevokeAsync(user);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize(AuthenticationSchemes = "Bearer")]
    public IActionResult Me() => Ok(new
    {
        id = User.FindFirstValue(ClaimTypes.NameIdentifier),
        name = User.Identity?.Name,
        roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value)
    });
}
