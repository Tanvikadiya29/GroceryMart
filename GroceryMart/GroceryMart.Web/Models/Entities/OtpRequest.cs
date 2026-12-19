using System;
using System.Collections.Generic;

namespace GroceryMart.Web.Models.Entities;

public partial class OtpRequest
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public int Purpose { get; set; }

    public string NewValue { get; set; } = null!;

    public string CodeHash { get; set; } = null!;

    public int Attempts { get; set; }

    public bool IsUsed { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
