using CareCurator.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

// Điểm khởi động của ứng dụng ASP.NET Core MVC CareCurator.
// File này cấu hình dependency injection, session, database và HTTP request pipeline.
var builder = WebApplication.CreateBuilder(args);

var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
var usePostgres = !string.IsNullOrWhiteSpace(databaseUrl);
var postgresConnectionString = usePostgres
    ? CreatePostgresConnectionString(databaseUrl!)
    : null;

var port = Environment.GetEnvironmentVariable("PORT");
if (int.TryParse(port, out var renderPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{renderPort}");
}

// MVC
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<CareCuratorContext>(options =>
{
    if (usePostgres)
    {
        options.UseNpgsql(postgresConnectionString);
        return;
    }

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Connection string 'DefaultConnection' is missing. Configure it using user secrets " +
            "or the ConnectionStrings__DefaultConnection environment variable.");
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

// Initialize a fresh PostgreSQL database for the Render demo.
try
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<CareCuratorContext>();

    if (usePostgres)
    {
        await dbContext.Database.EnsureCreatedAsync();

        if (!await dbContext.Services.AnyAsync())
        {
            dbContext.Services.AddRange(
                new Service
                {
                    ServiceName = "Chăm sóc y tế tại nhà",
                    Description = "Theo dõi sức khỏe và hỗ trợ chăm sóc y tế tại nhà.",
                    Price = 500000m,
                    DurationMinutes = 120,
                    ImageUrl = "/uploads/cham-soc-y-te.jpg"
                },
                new Service
                {
                    ServiceName = "Hỗ trợ sinh hoạt hàng ngày",
                    Description = "Hỗ trợ vệ sinh cá nhân, ăn uống và sinh hoạt hàng ngày.",
                    Price = 350000m,
                    DurationMinutes = 180,
                    ImageUrl = "/uploads/ho-tro-sinh-hoat.png"
                },
                new Service
                {
                    ServiceName = "Tư vấn dinh dưỡng",
                    Description = "Tư vấn dinh dưỡng và xây dựng thực đơn phù hợp.",
                    Price = 300000m,
                    DurationMinutes = 60,
                    ImageUrl = "/uploads/tu-van-dinh-duong.png"
                },
                new Service
                {
                    ServiceName = "Trị liệu và phục hồi chức năng",
                    Description = "Hỗ trợ vật lý trị liệu và phục hồi chức năng tại nhà.",
                    Price = 600000m,
                    DurationMinutes = 90,
                    ImageUrl = "/uploads/tri-lieu-phuc-hoi.png"
                },
                new Service
                {
                    ServiceName = "Đồng hành tinh thần",
                    Description = "Trò chuyện và đồng hành trong các hoạt động thường ngày.",
                    Price = 250000m,
                    DurationMinutes = 120,
                    ImageUrl = "/uploads/dong-hanh-tinh-than.png"
                },
                new Service
                {
                    ServiceName = "Nghỉ dưỡng ngắn hạn",
                    Description = "Gói chăm sóc tổng hợp trong thời gian ngắn.",
                    Price = 1500000m,
                    DurationMinutes = 480,
                    ImageUrl = "/uploads/nghi-duong-ngan-han.png"
                });
            await dbContext.SaveChangesAsync();
        }

        app.Logger.LogInformation("Render PostgreSQL database is ready.");
    }
    else if (await dbContext.Database.CanConnectAsync())
    {
        app.Logger.LogInformation("Database connection successful.");
    }
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "Database initialization error.");
    if (usePostgres)
    {
        throw;
    }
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

static string CreatePostgresConnectionString(string databaseUrl)
{
    if (!Uri.TryCreate(databaseUrl, UriKind.Absolute, out var uri) ||
        (uri.Scheme != "postgres" && uri.Scheme != "postgresql"))
    {
        throw new InvalidOperationException("DATABASE_URL must be a PostgreSQL connection URL.");
    }

    var credentials = uri.UserInfo.Split(':', 2);
    if (credentials.Length != 2 || string.IsNullOrWhiteSpace(uri.AbsolutePath))
    {
        throw new InvalidOperationException("DATABASE_URL is missing its database credentials or name.");
    }

    var connectionString = new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.IsDefaultPort ? 5432 : uri.Port,
        Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
        Username = Uri.UnescapeDataString(credentials[0]),
        Password = Uri.UnescapeDataString(credentials[1]),
        SslMode = SslMode.Require
    };

    return connectionString.ConnectionString;
}
