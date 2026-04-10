using Lab03.Models;
using Lab03.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Lab03.Data;
using Lab03.Services;
using jsreport.AspNetCore;
using jsreport.Local;
using jsreport.Binary;
using Rotativa.AspNetCore;
using Microsoft.AspNetCore.Identity.UI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddDefaultUI();

// Đăng ký EmailSender
builder.Services.AddTransient<IEmailSender, EmailSender>();

// Đăng ký OrderService
builder.Services.AddScoped<OrderService>();

// Add Razor Pages
builder.Services.AddRazorPages();

// Add repositories
builder.Services.AddScoped<IProductRepository, EFProductRepository>();
builder.Services.AddScoped<ICategoryRepository, EFCategoryRepository>();

// Add session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Đăng ký DiscountService
builder.Services.AddScoped<DiscountService>();

// ⬇️⬇️⬇️ THÊM 2 DÒNG NÀY ⬇️⬇️⬇️
builder.Services.AddHttpClient<IPaymentService, PaymentService>();

builder.Services.AddControllersWithViews().AddSessionStateTempDataProvider();
builder.Services.AddSession();

// Thêm jsreport
builder.Services.AddJsReport(new LocalReporting()
    .UseBinary(JsReportBinary.GetBinary())
    .AsUtility()
    .Create());
// Cấu hình Rotativa
RotativaConfiguration.Setup("wwwroot", "D:\\wkhtmltopdf\\bin");
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Product/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Add session middleware
app.UseSession();

// Configure endpoints
#pragma warning disable ASP0014
app.UseEndpoints(endpoints =>
{
    endpoints.MapControllerRoute(
        name: "Admin",
        pattern: "{area:exists}/{controller=Admin}/{action=Index}/{id?}");
    endpoints.MapControllerRoute(
        name: "Customer",
        pattern: "{controller=User}/{action=Index}/{id?}");
});
#pragma warning restore ASP0014

app.MapRazorPages();
app.Run();