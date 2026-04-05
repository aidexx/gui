using Microsoft.EntityFrameworkCore;
using MvcMovie.Data;
using BCrypt.Net;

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

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = "Server=localhost;Port=3306;Database=CinemaDb;Uid=root;Pwd=;";
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    db.Database.EnsureCreated();

    if (!db.Cinemas.Any())
    {
        db.Cinemas.AddRange(
            new MvcMovie.Models.Cinema { Name = "Cinema A", Rows = 5, SeatsPerRow = 8 },
            new MvcMovie.Models.Cinema { Name = "Cinema B", Rows = 6, SeatsPerRow = 10 },
            new MvcMovie.Models.Cinema { Name = "Cinema C", Rows = 4, SeatsPerRow = 6 }
        );
        db.SaveChanges();
    }

    if (!db.Users.Any())
    {
        var adminUser = new MvcMovie.Models.ApplicationUser
        {
            FirstName = "Admin",
            LastName = "User",
            PhoneNumber = "0000000000",
            Password = BCrypt.Net.BCrypt.HashPassword("admin123"),
            IsAdmin = true
        };
        db.Users.Add(adminUser);
        db.SaveChanges();
    }
}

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

app.Run();
