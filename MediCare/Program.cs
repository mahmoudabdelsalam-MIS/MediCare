using System.Security.Claims;
using MediCare.BLL;
using MediCare.BLL.Helpers;
using MediCare.DAL.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. تفعيل ASP.NET Core MVC (Controllers + Razor Views) + MemoryCache لتسريع الأداء
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();

// 2. ربط طبقة الـ BLL والـ DAL بالمشروع
builder.Services.AddBusinessLogicLayer(builder.Configuration);
builder.Services.AddSingleton<MediCare.Services.SiteContentService>();

// 3. إعدادات تسجيل الدخول بالـ Cookies لـ ASP.NET Core MVC
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Home/AccessDenied";
        options.LogoutPath = "/Account/Logout";

        // التأكد في كل طلب إن حساب المستخدم لسه Active
        options.Events.OnValidatePrincipal = async context =>
        {
            var userIdClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                context.RejectPrincipal();
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            var status = await db.ApplicationUsers.AsNoTracking()
                .Where(u => u.UserId == userId)
                .Select(u => u.AccountStatus)
                .FirstOrDefaultAsync();

            if (!string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
            {
                context.RejectPrincipal();
            }
        };
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    await DbInitializer.SeedAsync(scope.ServiceProvider);
}

app.Run();
