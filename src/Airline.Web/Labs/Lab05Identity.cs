using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Airline.Web.Labs;

public sealed class AccountsDb(DbContextOptions<AccountsDb> options) : IdentityDbContext<IdentityUser>(options);

public static class Lab05Identity
{
    public const string Admin = "Administrator";
    public const string Operator = "Operator";
    public static readonly string[] Roles = [Admin, Operator];

    internal static void Register(WebApplicationBuilder builder)
    {
        var connection = builder.Configuration.GetConnectionString("Accounts") ??
            "Data Source=" + Path.Combine(builder.Environment.ContentRootPath, "airline-lab05-accounts.db");
        builder.Services.AddDbContext<AccountsDb>(options => options.UseSqlite(connection));
        builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 10;
            options.Lockout.MaxFailedAccessAttempts = 5;
        }).AddEntityFrameworkStores<AccountsDb>().AddDefaultTokenProviders();
        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "Airline.Lab05.Auth";
            options.LoginPath = "/Accounts/Login";
            options.AccessDeniedPath = "/Accounts/Denied";
        });
        builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("ManageUsers", policy => policy.RequireRole(Admin));
            options.AddPolicy("Operate", policy => policy.RequireRole(Roles));
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireRole(Roles).Build();
        });
        builder.Services.AddDistributedMemoryCache();
        builder.Services.AddSession(options =>
        {
            options.Cookie.Name = "Airline.Lab05.Session";
            options.Cookie.IsEssential = true;
        });
    }

    internal static async Task PrepareAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<AccountsDb>().Database.EnsureCreatedAsync();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles)
        {
            if (!await roles.RoleExistsAsync(role))
                EnsureSuccess(await roles.CreateAsync(new IdentityRole(role)));
        }

        var accounts = services.GetRequiredService<UserManager<IdentityUser>>();
        var email = app.Configuration["Lab05:AdminEmail"];
        var password = app.Configuration["Lab05:AdminPassword"];
        if ((await accounts.GetUsersInRoleAsync(Admin)).Count > 0)
            return;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Для первого запуска задайте Lab05__AdminEmail и Lab05__AdminPassword.");

        var db = services.GetRequiredService<AccountsDb>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = new IdentityUser { Email = email, UserName = email };
        EnsureSuccess(await accounts.CreateAsync(user, password));
        EnsureSuccess(await accounts.AddToRoleAsync(user, Admin));
        await transaction.CommitAsync();
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
