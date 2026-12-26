using Microsoft.AspNetCore.DataProtection;
using GroceryMart.Web.Data;
using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models.Identity;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using GroceryMart.Web.Repositories.Implementations;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Implementations;
using GroceryMart.Web.Services.Interfaces;
using GroceryMart.Web.Services.Payments;
using Microsoft.EntityFrameworkCore;

AppDomain.CurrentDomain.UnhandledException += (_, e) => GroceryMart.Web.Infrastructure.StartupErrorLog.Write(e.ExceptionObject);

GroceryMart.Web.Infrastructure.StartupErrorLog.Step("1 process started, base dir " + AppContext.BaseDirectory);
AppDomain.CurrentDomain.FirstChanceException += (_, e) => { if (e.Exception is not OperationCanceledException) GroceryMart.Web.Infrastructure.StartupErrorLog.Step("first-chance: " + e.Exception.GetType().Name + ": " + e.Exception.Message); };

var builder = WebApplication.CreateBuilder(args);
GroceryMart.Web.Infrastructure.StartupErrorLog.Step("2 builder created, environment " + builder.Environment.EnvironmentName);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is missing. Set it in Manage User Secrets.");

builder.Services.AddDbContext<GroceryMartDbContext>(options =>
    options.UseNpgsql(connectionString));

// Identity has its own DbContext (users, roles ...) on the same database.
builder.Services.AddDbContext<AppIdentityDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<AppIdentityDbContext>();

// ---- Dual auth (plan section 04): cookie for MVC pages, JWT bearer for /api/* ----
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException(
        "Jwt:Key is missing or shorter than 32 characters. Set it in Manage User Secrets.");

builder.Services.AddAuthentication(options =>
    {
        // AddIdentity made the cookie the default for everything; replace authenticate/challenge/forbid
        // with a "Smart" scheme that picks cookie or JWT per request. Sign-in stays on the cookie.
        options.DefaultAuthenticateScheme = "Smart";
        options.DefaultChallengeScheme = "Smart";
        options.DefaultForbidScheme = "Smart";
    })
    .AddPolicyScheme("Smart", "Cookie or JWT", options =>
    {
        options.ForwardDefaultSelector = context =>
            context.Request.Path.StartsWithSegments("/api")
                ? JwtBearerDefaults.AuthenticationScheme
                : IdentityConstants.ApplicationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    });

// The login cookie: where to send guests, and how long a session lasts.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// Scoped = one instance per HTTP request, matching the DbContext they share.
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IHomeService, HomeService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IAdminCategoryService, AdminCategoryService>();
builder.Services.AddScoped<IAdminProductService, AdminProductService>();
builder.Services.AddScoped<IImageService, ImageService>();
builder.Services.AddScoped<ITaxRepository, TaxRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IAdminTaxService, AdminTaxService>();
builder.Services.AddScoped<IAdminOrderService, AdminOrderService>();
builder.Services.AddScoped<IJwtService, JwtService>();

// NotAdmin: guests and customers pass; admins and delivery agents do not (they never shop). Used by the cart, checkout, orders, wallet.
builder.Services.AddAuthorization(o =>
    o.AddPolicy(AppPolicies.NotAdmin, p => p.RequireAssertion(ctx => !ctx.User.IsInRole(AppRoles.Admin) && !ctx.User.IsInRole(AppRoles.DeliveryAgent))));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICartOwnerAccessor, CartOwnerAccessor>();
builder.Services.AddScoped<ICartRepository, CartRepository>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<ITaxService, TaxService>();
builder.Services.AddScoped<ICheckoutService, CheckoutService>();
builder.Services.AddScoped<ICustomerOrderService, CustomerOrderService>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IReceiptService, ReceiptService>();

// E-mail. Singleton is fine: it only needs configuration and logging, and it is sent in the background after the response.
builder.Services.AddSingleton<IEmailService, EmailService>();
builder.Services.AddScoped<IAddressRepository, AddressRepository>();
builder.Services.AddScoped<IOtpRepository, OtpRepository>();
builder.Services.AddScoped<IAddressService, AddressService>();
builder.Services.AddScoped<IOtpService, OtpService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IWalletRepository, WalletRepository>();
builder.Services.AddScoped<IWalletService, WalletService>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IDeliveryService, DeliveryService>();

// Payments. Today: the FAKE gateway (Razorpay needs a PAN-based account). It is for development, or for a clearly
// labelled DEMO site: outside Development it refuses to start unless Payment:AllowFakeGateway=true AND a private
// Payment:FakeSecret is set (the default secret is public in the repository). When Razorpay keys exist, add a
// RazorpayGateway class and switch this ONE registration to it.
if (!builder.Environment.IsDevelopment())
{
    if (!builder.Configuration.GetValue<bool>("Payment:AllowFakeGateway"))
        throw new InvalidOperationException("The fake payment gateway is for development only. Add the Razorpay gateway, or set Payment:AllowFakeGateway=true for a demo site.");
    if (string.IsNullOrWhiteSpace(builder.Configuration["Payment:FakeSecret"]) || builder.Configuration["Payment:FakeSecret"]!.Length < 24)
        throw new InvalidOperationException("Payment:FakeSecret must be set to a private random value of at least 24 characters on a deployed demo site.");
}
builder.Services.AddScoped<IPaymentGateway, FakePaymentGateway>();


// Login cookies and anti-forgery tokens are protected with keys. On shared hosting the default key location is not
// kept between restarts, which would log everybody out and break open forms. Keep the keys on disk instead
// (App_Data is outside wwwroot, so it is never served to browsers).
if (!builder.Environment.IsDevelopment())
{
    builder.Services.AddDataProtection()
        .SetApplicationName("GroceryMart")
        .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")));
}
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

app.UseAuthentication();   // reads the cookie and works out WHO the user is (must come first)
app.UseAuthorization();    // then decides WHAT that user may do

GroceryMart.Web.Infrastructure.StartupErrorLog.Step("3 app built, seeding database");
await IdentitySeeder.SeedAsync(app.Services);
GroceryMart.Web.Infrastructure.StartupErrorLog.Step("4 seeding done, starting web server");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
