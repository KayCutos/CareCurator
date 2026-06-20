using CareCurator.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// ✅ ĐÃ ĐỔI: Dùng SQL Server thay vì MySQL
builder.Services.AddDbContext<CareCuratorContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrEmpty(connectionString))
    {
        throw new InvalidOperationException(
            "Connection string 'DefaultConnection' not found in appsettings.json. " +
            "Please check your configuration file and ensure the database connection is properly configured.");
    }
    options.UseSqlServer(connectionString);
});

// Session (dùng cho đăng nhập đơn giản)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout        = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly    = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
});

// Add Logging
builder.Services.AddLogging(config =>
{
    config.AddConsole();
    config.AddDebug();
});

var app = builder.Build();

// Kiểm tra & initialize database
try
{
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<CareCuratorContext>();
        // Test connection
        if (dbContext.Database.CanConnect())
        {
            app.Logger.LogInformation("✅ Database connection successful!");
            // Uncomment if you want auto-migrate on startup
            // dbContext.Database.Migrate();
        }
        else
        {
            app.Logger.LogWarning("⚠️ Cannot connect to database. Check your connection string.");
        }
    }
}
catch (Exception ex)
{
    app.Logger.LogError($"❌ Database initialization error: {ex.Message}");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Force charset utf-8 on HTML responses to avoid encoding issues in some clients
app.Use(async (context, next) =>
{
    // let pipeline run and then adjust header if it's an HTML response
    await next();

    try
    {
        if (context.Response.ContentType != null && context.Response.ContentType.Contains("text/html", StringComparison.OrdinalIgnoreCase))
        {
            if (!context.Response.ContentType.Contains("charset", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.ContentType = context.Response.ContentType + "; charset=utf-8";
            }
        }
    }
    catch
    {
        // ignore
    }
});

app.UseRouting();

// Session phải đứng trước Authorization
app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
