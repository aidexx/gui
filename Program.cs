using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using MvcRental.Data;
using MvcRental.Models.Account;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(24);
    options.Cookie.IsEssential = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
    options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
});

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json")
    .Build();

var connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

builder.Services.AddDbContext<RentalDbContext>(options =>
{
 options.UseSqlServer(connectionString);
});

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RentalDbContext>();

    await db.Database.EnsureCreatedAsync();

    var adminExists = db.Users.Where(u => u.IsAdmin).Any();
    if (!adminExists)
    {
        _ = db.Users.Update(new ApplicationUser() 
        { 
            FirstName = "admin",
            LastName = "admin",
            PhoneNumber = "+123456",
            IsAdmin = true,
            Balance = 999999999999999,
            Password = BCrypt.Net.BCrypt.HashPassword(configuration.GetValue<string>("DefaultPassword")),
        });
        await db.SaveChangesAsync();
    }
}

var culture = new CultureInfo("en-US");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await app.RunAsync();
