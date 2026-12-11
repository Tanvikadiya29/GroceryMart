using System.Text.RegularExpressions;

namespace GroceryMart.Web.Infrastructure;

public static class SlugHelper
{
    // "Dairy & Eggs" -> "dairy-and-eggs". Only a-z, 0-9 and single hyphens survive.
    public static string Generate(string text)
    {
        var slug = text.Trim().ToLowerInvariant().Replace("&", " and ");
        slug = Regex.Replace(slug, "[^a-z0-9]+", "-").Trim('-');
        if (slug.Length > 100) slug = slug[..100].TrimEnd('-');
        return slug.Length == 0 ? "item" : slug;
    }
}
