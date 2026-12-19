using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.Identity;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace GroceryMart.Web.Services.Implementations;

// One-time codes for changing e-mail or mobile. Rules: 6 digits, valid 10 minutes, 5 wrong guesses kill the code,
// one new code per 60 seconds, at most 5 codes per hour. Only a keyed hash of the code is stored.
public class OtpService : IOtpService
{
    public const int ValidMinutes = 10;
    private const int MaxAttempts = 5;
    private const int CooldownSeconds = 60;
    private const int MaxPerHour = 5;

    private readonly IOtpRepository _otps;
    private readonly IEmailService _email;
    private readonly UserManager<AppUser> _users;
    private readonly byte[] _key;

    public OtpService(IOtpRepository otps, IEmailService email, UserManager<AppUser> users, IConfiguration config)
    {
        _otps = otps;
        _email = email;
        _users = users;
        // The hash is keyed with a server secret, so a leaked database alone cannot be used to guess the 6 digits offline.
        _key = Encoding.UTF8.GetBytes(config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured."));
    }

    private static DateTime Now => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    // ---------- validation helpers (also used by the controller through StartAsync) ----------

    private static readonly Regex MobileRegex = new(@"^[6-9]\d{9}$", RegexOptions.Compiled);

    // "+91 98765-43210", "098765 43210", "9876543210" -> "9876543210"; anything else -> null.
    public static string? NormalizeMobile(string raw)
    {
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.Length == 12 && digits.StartsWith("91")) digits = digits[2..];
        else if (digits.Length == 11 && digits.StartsWith('0')) digits = digits[1..];
        return MobileRegex.IsMatch(digits) ? digits : null;
    }

    private static string? NormalizeEmail(string raw)
    {
        raw = raw.Trim();
        if (raw.Length > 256) return null;
        try
        {
            var addr = new MailAddress(raw);
            return addr.Address == raw && raw.Contains('.') ? raw.ToLowerInvariant() : null;
        }
        catch (FormatException) { return null; }
    }

    private string Hash(string userId, OtpPurpose purpose, string newValue, string code)
    {
        using var hmac = new HMACSHA256(_key);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{userId}|{(int)purpose}|{newValue}|{code}")));
    }

    // ---------- start ----------

    public async Task<OtpStartResult> StartAsync(AppUser user, OtpPurpose purpose, string rawNewValue)
    {
        string newValue;
        if (purpose == OtpPurpose.EmailChange)
        {
            var email = NormalizeEmail(rawNewValue);
            if (email is null) return new OtpStartResult(false, "Enter a valid email address.");
            if (string.Equals(email, user.Email, StringComparison.OrdinalIgnoreCase))
                return new OtpStartResult(false, "That is already your email address.");
            var existing = await _users.FindByEmailAsync(email);
            if (existing is not null && existing.Id != user.Id)
                return new OtpStartResult(false, "That email address is already used by another account.");
            newValue = email;
        }
        else
        {
            var mobile = NormalizeMobile(rawNewValue);
            if (mobile is null) return new OtpStartResult(false, "Enter a valid 10-digit Indian mobile number (starts with 6-9).");
            if (mobile == user.PhoneNumber) return new OtpStartResult(false, "That is already your mobile number.");
            newValue = mobile;
        }

        var latest = await _otps.GetLatestAsync(user.Id, (int)purpose);
        if (latest is not null && (Now - latest.CreatedAt).TotalSeconds < CooldownSeconds)
        {
            var wait = CooldownSeconds - (int)(Now - latest.CreatedAt).TotalSeconds;
            return new OtpStartResult(false, $"Please wait {wait} seconds before asking for another code.");
        }
        if (await _otps.CountSinceAsync(user.Id, (int)purpose, Now.AddHours(-1)) >= MaxPerHour)
            return new OtpStartResult(false, "Too many codes requested. Please try again in an hour.");

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var otp = new OtpRequest
        {
            UserId = user.Id, Purpose = (int)purpose, NewValue = newValue,
            CodeHash = Hash(user.Id, purpose, newValue, code),
            ExpiresAt = Now.AddMinutes(ValidMinutes), CreatedAt = Now
        };
        await _otps.AddAsync(otp);

        // E-mail change: the code goes to the NEW address (proves it is theirs).
        // Mobile change: no SMS service yet, so it goes to the current e-mail (proves the account owner approves).
        var sentTo = purpose == OtpPurpose.EmailChange ? newValue : user.Email!;
        var reason = purpose == OtpPurpose.EmailChange
            ? "Use this code to confirm your new email address for your GroceryMart account."
            : $"Use this code to confirm changing the mobile number on your GroceryMart account to +91 {newValue}.";

        var sent = await _email.SendOtpEmailAsync(sentTo, user.FullName, code, reason, ValidMinutes);
        if (!sent)
        {
            await _otps.DeleteAsync(otp);   // a code nobody received must not count against the limits
            return new OtpStartResult(false, "We could not send the code right now. Please try again in a few minutes.");
        }
        return new OtpStartResult(true, SentTo: sentTo);
    }

    // ---------- verify ----------

    public async Task<OtpVerifyResult> VerifyAsync(AppUser user, OtpPurpose purpose, string code)
    {
        var otp = await _otps.GetLatestAsync(user.Id, (int)purpose);
        if (otp is null || otp.IsUsed || otp.ExpiresAt < Now)
            return new OtpVerifyResult(false, "This code has expired. Please request a new one.");

        var expected = Hash(user.Id, purpose, otp.NewValue, code.Trim());
        var ok = CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(otp.CodeHash));
        if (!ok)
        {
            otp.Attempts++;
            if (otp.Attempts >= MaxAttempts) otp.IsUsed = true;
            await _otps.SaveAsync();
            return new OtpVerifyResult(false, otp.IsUsed
                ? "Too many wrong attempts. Please request a new code."
                : $"That code is not correct. {MaxAttempts - otp.Attempts} attempt(s) left.");
        }

        otp.IsUsed = true;                 // a code works exactly once
        await _otps.SaveAsync();
        return new OtpVerifyResult(true, NewValue: otp.NewValue);
    }

    public async Task<PendingOtp?> GetPendingAsync(AppUser user, OtpPurpose purpose)
    {
        var otp = await _otps.GetLatestAsync(user.Id, (int)purpose);
        if (otp is null || otp.IsUsed || otp.ExpiresAt < Now) return null;
        return new PendingOtp(otp.NewValue, purpose == OtpPurpose.EmailChange ? otp.NewValue : user.Email!);
    }
}
