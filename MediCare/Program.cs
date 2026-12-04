using System.Security.Claims;
using MediCare.BLL;
using MediCare.BLL.Helpers;
using MediCare.DAL.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. تفعيل الـ Controllers (هترجع JSON لشاشات React)
builder.Services.AddControllersWithViews();

// 2. ربط طبقة الـ BLL والـ DAL بالمشروع 
builder.Services.AddBusinessLogicLayer(builder.Configuration);

// 3. إعداد الـ CORS عشان مشروع React يقدر يكلم الباك إند ويبعت/يستقبل Cookies
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactWithCookies", policy =>
    {
        // ملحوظة مهمة: لازم نكتب رابط الـ React بالظبط (مينفعش AllowAnyOrigin مع الكوكيز)
        // غالباً Vite بيشتغل على 5173 و Create-React-App على 3000، فحطينا الاتنين احتياطي
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // السطر ده أساسي عشان المتصفح يسمح بمرور الـ Cookie
    });
});

// 4. إعدادات تسجيل الدخول بالـ Cookies بحيث تشتغل مع React المنفصل
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true; // حماية الكوكي من السرقة بالجافاسكريبت
        // في التطوير بنسمح بالكوكي على http عشان React المحلي يشتغل، وفي الإنتاج لازم HTTPS
        var isDevelopment = builder.Environment.IsDevelopment();
        options.Cookie.SameSite = isDevelopment ? SameSiteMode.Lax : SameSiteMode.None;
        options.Cookie.SecurePolicy = isDevelopment ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);

        // كل طلب بنتأكد إن صاحب الكوكي حسابه لسه شغال، عشان لو الأدمن وقّفه ما يفضلش شغال بجلسة قديمة
        options.Events.OnValidatePrincipal = async context =>
        {
            var userIdClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                context.RejectPrincipal();
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            var user = await db.ApplicationUsers.AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null || !string.Equals(user.AccountStatus, "Active", StringComparison.OrdinalIgnoreCase))
            {
                context.RejectPrincipal();
            }
        };

        // بدل ما يحول لصفحة HTML لما اليوزر يكون مش مسجل دخول، يرجع كود 401 أو 403 للـ React
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseStaticFiles();

app.UseRouting();

// 5. تفعيل الـ CORS (لازم ييجي بعد UseRouting وقبل UseAuthentication)
app.UseCors("AllowReactWithCookies");

// 6. تفعيل التحقق من الهوية والصلاحيات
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