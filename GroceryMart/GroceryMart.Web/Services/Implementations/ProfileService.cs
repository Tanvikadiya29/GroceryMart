using GroceryMart.Web.Models;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace GroceryMart.Web.Services.Implementations;

public class ProfileService : IProfileService
{
    private readonly UserManager<AppUser> _users;
    private readonly IImageService _images;
    private readonly IEmailService _email;

    public ProfileService(UserManager<AppUser> users, IImageService images, IEmailService email)
    {
        _users = users;
        _images = images;
        _email = email;
    }

    public async Task<ProfileEditViewModel?> GetAsync(string userId)
    {
        var u = await _users.FindByIdAsync(userId);
        if (u is null) return null;
        return new ProfileEditViewModel
        {
            FullName = u.FullName, DateOfBirth = u.DateOfBirth, Gender = u.Gender,
            Email = u.Email ?? "", PhoneNumber = u.PhoneNumber, ProfilePhoto = u.ProfilePhoto,
            IsAdmin = await _users.IsInRoleAsync(u, AppRoles.Admin)
        };
    }

    public async Task<ServiceResult> UpdateAsync(string userId, ProfileEditViewModel f)
    {
        var u = await _users.FindByIdAsync(userId);
        if (u is null) return new ServiceResult(false, "Account not found.");

        if (f.DateOfBirth is { } dob)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));   // +1 day: tolerate time zones ahead of UTC
            if (dob >= today || dob < new DateOnly(1900, 1, 1)) return new ServiceResult(false, "Enter a valid date of birth.");
        }
        if (f.Gender is { } g && !Enum.IsDefined(g)) return new ServiceResult(false, "Choose a valid gender option.");

        // Photo first, so a bad file leaves everything else unchanged.
        string? newPhoto = null;
        if (f.Photo is { Length: > 0 })
        {
            var (file, error) = await _images.SaveAvatarAsync(f.Photo);
            if (file is null) return new ServiceResult(false, error);
            newPhoto = file;
        }

        var oldPhoto = u.ProfilePhoto;
        u.FullName = f.FullName.Trim();
        u.DateOfBirth = f.DateOfBirth;
        u.Gender = f.Gender;
        if (newPhoto is not null) u.ProfilePhoto = newPhoto;
        else if (f.RemovePhoto) u.ProfilePhoto = null;

        var result = await _users.UpdateAsync(u);
        if (!result.Succeeded)
        {
            _images.DeleteAvatar(newPhoto);                       // do not leave an orphan file behind
            return new ServiceResult(false, string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        if (u.ProfilePhoto != oldPhoto) _images.DeleteAvatar(oldPhoto);   // replaced or removed: the old file goes
        return new ServiceResult(true);
    }

    public async Task<ServiceResult> ApplyEmailChangeAsync(AppUser user, string newEmail)
    {
        var old = user.Email!;
        var r1 = await _users.SetEmailAsync(user, newEmail);
        if (!r1.Succeeded) return new ServiceResult(false, string.Join(" ", r1.Errors.Select(e => e.Description)));
        var r2 = await _users.SetUserNameAsync(user, newEmail);   // the e-mail is also the login name
        if (!r2.Succeeded)
        {
            await _users.SetEmailAsync(user, old);                 // put it back: the two must always match
            return new ServiceResult(false, string.Join(" ", r2.Errors.Select(e => e.Description)));
        }

        user.EmailConfirmed = true;                                // the OTP proved the owner can read it
        await _users.UpdateAsync(user);

        _ = _email.SendEmailChangedNoticeAsync(old, user.FullName, newEmail);
        return new ServiceResult(true);
    }

    public async Task<ServiceResult> ApplyMobileChangeAsync(AppUser user, string newMobile)
    {
        var r = await _users.SetPhoneNumberAsync(user, newMobile);
        return r.Succeeded ? new ServiceResult(true) : new ServiceResult(false, string.Join(" ", r.Errors.Select(e => e.Description)));
    }
}
