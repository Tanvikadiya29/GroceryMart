using System.ComponentModel.DataAnnotations;
using GroceryMart.Web.Models.Enums;

namespace GroceryMart.Web.Models.ViewModels;

// Posted by the profile form. Email and mobile are NOT here: they change only through the OTP flow.
public class ProfileEditViewModel
{
    [Required, StringLength(200), Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    public Gender? Gender { get; set; }

    public IFormFile? Photo { get; set; }
    public bool RemovePhoto { get; set; }

    // ----- shown, never posted (rebuilt by the server) -----
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? ProfilePhoto { get; set; }
    public bool IsAdmin { get; set; }
}

// Used for the avatar shown in the header and on the profile page.
public record AvatarModel(string? Photo, string Name, string SizeClass);

// Step 1 of changing e-mail or mobile: "what is the new value?"
public class ChangeContactViewModel
{
    public OtpPurpose Purpose { get; set; }

    [Required, StringLength(256), Display(Name = "New value")]
    public string NewValue { get; set; } = string.Empty;

    public string? CurrentValue { get; set; }
}

// Step 2: "enter the code we mailed you".
public class VerifyOtpViewModel
{
    public OtpPurpose Purpose { get; set; }

    [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "Enter the 6-digit code.")]
    public string Code { get; set; } = string.Empty;

    // shown only
    public string SentTo { get; set; } = string.Empty;
    public string NewValue { get; set; } = string.Empty;
}

public class AddressFormViewModel
{
    public int Id { get; set; }

    [Required]
    public AddressType Type { get; set; } = AddressType.Home;

    [StringLength(50), Display(Name = "Label (optional)")]
    public string? Label { get; set; }

    [Required, StringLength(200), Display(Name = "Recipient name")]
    public string RecipientName { get; set; } = string.Empty;

    [Required, StringLength(500), Display(Name = "Address")]
    public string AddressLine { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "Enter a valid 6-digit pincode.")]
    public string Pincode { get; set; } = string.Empty;

    // shown only: which of Home/Work the user already has (so the form can disable them)
    public bool HasHome { get; set; }
    public bool HasWork { get; set; }
}
