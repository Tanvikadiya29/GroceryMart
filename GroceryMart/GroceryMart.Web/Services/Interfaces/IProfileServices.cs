using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public record OtpStartResult(bool Succeeded, string? Error = null, string? SentTo = null);
public record OtpVerifyResult(bool Succeeded, string? Error = null, string? NewValue = null);
public record PendingOtp(string NewValue, string SentTo);

public interface IProfileService
{
    Task<ProfileEditViewModel?> GetAsync(string userId);
    Task<ServiceResult> UpdateAsync(string userId, ProfileEditViewModel form);

    // Called only AFTER the OTP was verified.
    Task<ServiceResult> ApplyEmailChangeAsync(AppUser user, string newEmail);
    Task<ServiceResult> ApplyMobileChangeAsync(AppUser user, string newMobile);
}

public interface IOtpService
{
    Task<OtpStartResult> StartAsync(AppUser user, OtpPurpose purpose, string rawNewValue);
    Task<OtpVerifyResult> VerifyAsync(AppUser user, OtpPurpose purpose, string code);
    Task<PendingOtp?> GetPendingAsync(AppUser user, OtpPurpose purpose);   // an unexpired, unused code, if any
}

public interface IAddressService
{
    Task<List<AddressFormViewModel>> ListAsync(string userId);
    Task<AddressFormViewModel?> GetFormAsync(string userId, int? id);      // id null = a blank "add" form
    Task<ServiceResult> SaveAsync(string userId, AddressFormViewModel form);
    Task<bool> DeleteAsync(string userId, int id);
}
