using System;
using System.Collections.Generic;

namespace GroceryMart.Web.Models.Entities;

public partial class PageView
{
    public long Id { get; set; }

    public string Path { get; set; } = null!;

    public string? UserId { get; set; }

    public string? SessionId { get; set; }

    public string? IpAddress { get; set; }

    public DateTime Timestamp { get; set; }
}
