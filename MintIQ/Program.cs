using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using MintIQ.Data;
using MintIQ.ML;
using MintIQ.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Підключення до PostgreSQL
builder.Services.AddDbContext<MintIQDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Сервіси
builder.Services.AddScoped<AuctionLotService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<ImageEvaluationService>();
builder.Services.AddScoped<PriceAnalysisService>();
builder.Services.AddScoped<RecommendationService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<MLService>();

// MVC + Razor
builder.Services.AddControllersWithViews();

// Аутентифікація через cookies
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
    });

// Сесія
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".MintIQ.Session";
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Доступ до HttpContext
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Міграція + сидер
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MintIQDbContext>();
    // db.Database.Migrate();
    // SeedData.Initialize(db);
}

// Middleware pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Shared/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Додаткове джерело статичних файлів для Parsed/
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(Directory.GetCurrentDirectory(), "Parsed")),
    RequestPath = "/Parsed"
});

app.UseRouting();

//обов'язково в такому порядку
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

// Стартовий маршрут
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
