using System;
using System.Collections.Generic;

namespace GroceryMart.Web.Models.Entities;

public partial class UserAddress
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public int Type { get; set; }

    public string? Label { get; set; }

    public string RecipientName { get; set; } = null!;

    public string AddressLine { get; set; } = null!;

    public string City { get; set; } = null!;

    public string Pincode { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
