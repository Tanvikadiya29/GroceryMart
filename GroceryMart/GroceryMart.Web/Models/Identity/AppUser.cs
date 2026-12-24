using Microsoft.AspNetCore.Identity;

namespace GroceryMart.Web.Models.Identity;

// IdentityUser already supplies Id, UserName, Email, PasswordHash, lockout fields and so on.
// We only add the GroceryMart-specific columns that exist on the users table.
public class AppUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Pincode { get; set; }
    public string? ProfilePhoto { get; set; }          // file name inside wwwroot/images/avatars
    public DateOnly? DateOfBirth { get; set; }
    public Models.Enums.Gender? Gender { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }       // delivery agents: true until they replace the admin's temporary password
    public DateTime CreatedAt { get; set; }

    // For the /api JWT flow: SHA-256 hash of the current refresh token, and when it expires.
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
}
