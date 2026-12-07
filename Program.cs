using MediBook.Data;
using MediBook.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebApplication2.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddHttpClient<OpenAiAssistantService>(client =>
    client.BaseAddress = new Uri("https://api.openai.com/v1/"));
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("The DefaultConnection connection string is missing.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddDefaultUI();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        var loginPage = context.Request.Path.StartsWithSegments("/Admin")
            ? "/Identity/Account/AdminLogin"
            : "/Identity/Account/Login";
        var returnUrl = Uri.EscapeDataString(
            $"{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}");
        context.Response.Redirect($"{loginPage}?ReturnUrl={returnUrl}");
        return Task.CompletedTask;
    };
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var dbContext = services.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var roleName in new[] { "Admin", "Patient" })
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(error => error.Description)));
            }
        }
    }

    var adminEmail = builder.Configuration["AdminAccount:Email"];
    var adminPassword = builder.Configuration["AdminAccount:Password"];
    if (string.IsNullOrWhiteSpace(adminEmail) != string.IsNullOrWhiteSpace(adminPassword))
    {
        throw new InvalidOperationException(
            "Configure both AdminAccount:Email and AdminAccount:Password to provision the administrator account.");
    }

    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };
            var createResult = await userManager.CreateAsync(adminUser, adminPassword);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not create the configured administrator account: "
                    + string.Join("; ", createResult.Errors.Select(error => error.Description)));
            }
        }

        var existingRoles = await userManager.GetRolesAsync(adminUser);
        var otherRoles = existingRoles.Where(roleName => roleName != "Admin").ToArray();
        if (otherRoles.Length > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(adminUser, otherRoles);
            if (!removeResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not update the configured administrator roles: "
                    + string.Join("; ", removeResult.Errors.Select(error => error.Description)));
            }
        }

        if (!existingRoles.Contains("Admin"))
        {
            var addResult = await userManager.AddToRoleAsync(adminUser, "Admin");
            if (!addResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not assign the Admin role to the configured administrator: "
                    + string.Join("; ", addResult.Errors.Select(error => error.Description)));
            }
        }
    }
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();
