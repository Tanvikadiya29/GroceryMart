using GroceryMart.Web.Data;
using GroceryMart.Web.Repositories.Implementations;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Implementations;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is missing. Set it in Manage User Secrets.");

builder.Services.AddDbContext<GroceryMartDbContext>(options =>
    options.UseNpgsql(connectionString));

// Scoped = one instance per HTTP request, matching the DbContext they share.
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IHomeService, HomeService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
