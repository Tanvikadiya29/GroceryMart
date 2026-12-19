using System.Text.RegularExpressions;
using GroceryMart.Web.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Data;

// Hand-written on purpose: the scaffolded GroceryMartDbContext can be regenerated with -Force
// without ever touching this mapping. This context only knows the Identity tables.
public class AppIdentityDbContext : IdentityDbContext<AppUser, IdentityRole, string>
{
    public AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);   // let Identity build its default model first

        // Our tables are named users, roles, user_roles ... not AspNetUsers.
        builder.Entity<AppUser>().ToTable("users");
        builder.Entity<IdentityRole>().ToTable("roles");
        builder.Entity<IdentityUserRole<string>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<string>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<string>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<string>>().ToTable("user_tokens");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("role_claims");

        // Rename every column to snake_case (EmailConfirmed -> email_confirmed).
        foreach (var entity in builder.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
                property.SetColumnName(ToSnakeCase(property.Name));

        // The two names plain snake_case gets wrong: our columns are "username" and "normalized_username".
        builder.Entity<AppUser>().Property(u => u.UserName).HasColumnName("username");
        builder.Entity<AppUser>().Property(u => u.NormalizedUserName).HasColumnName("normalized_username");

        builder.Entity<AppUser>().Property(u => u.Gender).HasConversion<short?>();   // the column is smallint

        builder.Entity<AppUser>().Property(u => u.RefreshTokenExpiry)
            .HasColumnType("timestamp without time zone");   // same Npgsql DateTime rule as created_at

        // created_at has DEFAULT NOW() in the database; let it fill the value on insert.
        // The column is plain "timestamp" (no time zone), but Npgsql maps DateTime to timestamptz
        // by default and rejects DateTimes of unspecified Kind, so say the type explicitly.
        builder.Entity<AppUser>().Property(u => u.CreatedAt)
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("NOW()")
            .ValueGeneratedOnAdd();
    }

    private static string ToSnakeCase(string name) =>
        Regex.Replace(name, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
}
