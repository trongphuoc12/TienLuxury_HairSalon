using DotNetEnv;
using HairSalonWeb.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using TienLuxury.Areas.Admin.Services;
using TienLuxury.Data;
using TienLuxury.Models;
using TienLuxury.Services;

Env.Load();

var builder = WebApplication.CreateBuilder(args);

var cultureInfo = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
    })
    .AddGoogle(options =>
    {
        options.ClientId = builder.Configuration["Authentication:Google:ClientId"];
        options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    });

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddRouting(options => options.LowercaseUrls = true);

var mongoSection = builder.Configuration.GetSection("MongoDBSettings");
var mongoDBSettings = mongoSection.Get<MongoDBSettings>();
var atlasUri = mongoDBSettings?.AtlasURI ?? "mongodb://localhost:27017";
var mongoPassword = Environment.GetEnvironmentVariable("MONGODB_PASSWORD") ?? string.Empty;
if (!string.IsNullOrEmpty(atlasUri) && atlasUri.Contains("<PASSWORD>", StringComparison.Ordinal))
{
    atlasUri = atlasUri.Replace("<PASSWORD>", mongoPassword, StringComparison.Ordinal);
}

var connectionString = string.IsNullOrWhiteSpace(mongoDBSettings?.ConnectionString)
    ? atlasUri
    : mongoDBSettings.ConnectionString;
var databaseName = string.IsNullOrWhiteSpace(mongoDBSettings?.DatabaseName)
    ? "TienLuxuryDB"
    : mongoDBSettings.DatabaseName;

builder.Services.AddSingleton<MongoDB.Driver.IMongoClient>(_ =>
    new MongoDB.Driver.MongoClient(connectionString));

builder.Services.AddScoped<MongoDB.Driver.IMongoDatabase>(sp =>
    sp.GetRequiredService<MongoDB.Driver.IMongoClient>().GetDatabase(databaseName));

builder.Services.Configure<MongoDBSettings>(mongoSection);

builder.Services.AddDbContext<DBContext>(options =>
    options.UseMongoDB(connectionString, databaseName));

builder.Services.AddScoped<IAdminAccountService, AdminAccountService>();
builder.Services.AddScoped<IServiceService, ServiceService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<IReservationDetailService, ReservationDetailService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IInvoiceDetailsService, InvoiceDetailsService>();
builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IVoucherService, VoucherService>();
builder.Services.AddScoped<GeminiService>();
builder.Services.AddScoped<ChatDataService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var database = services.GetRequiredService<MongoDB.Driver.IMongoDatabase>();
        await TienLuxury.Helpers.DbSeeder.SeedData(database);
        Console.WriteLine(">>> Hệ thống Seed Data đã kiểm tra xong!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($">>> Lỗi khi Seed Data: {ex.Message}");
    }
}

app.UseSession();
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
