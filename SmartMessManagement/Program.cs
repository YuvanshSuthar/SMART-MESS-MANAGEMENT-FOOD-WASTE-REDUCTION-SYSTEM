using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SmartMessManagement.Data;

var builder = WebApplication.CreateBuilder(args);

// Add MVC services.
builder.Services.AddControllersWithViews();

// Database configuration: Seamlessly supports SQLite (ideal for EC2 t3.micro & demos) or SQL Server
bool useSqlite = builder.Configuration.GetValue<bool>("UseSqlite", true);
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Data Source=smartmess.db";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (useSqlite || connectionString.Contains(".db", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlite(connectionString.Contains(".db") ? connectionString : "Data Source=smartmess.db");
    }
    else
    {
        options.UseSqlServer(connectionString);
    }
});

// Enable cookie-based login authentication.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Home/Login";
        options.AccessDeniedPath = "/Home/Login";
        options.Cookie.Name = "SmartMess.Auth";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Auto-create database tables and seed test data
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        DbInitializer.Initialize(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Only redirect to HTTPS locally — behind AWS ALB, traffic arrives on HTTP
if (!app.Environment.IsProduction())
{
    app.UseHttpsRedirection();
}
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// AWS Application Load Balancer Target Group Health Check endpoint
app.MapGet("/health", () => Results.Ok(new
{
    app = "SmartMessManagement",
    status = "ok",
    instance = Environment.MachineName,
    timestamp = DateTime.UtcNow
}));

app.Run();
