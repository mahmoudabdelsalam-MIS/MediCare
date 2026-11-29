using MediCare.BLL;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// 1. تفعيل الـ MVC (Controllers + Views)
builder.Services.AddControllersWithViews();

// 2. ربط طبقة الـ BLL والـ DAL بالمشروع
builder.Services.AddBusinessLogicLayer(builder.Configuration);

// 3. إعدادات تسجيل الدخول بالـ Cookies
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login"; // لو حد مش مسجل دخول وحاول يفتح صفحة محمية، يوديه هنا
        options.AccessDeniedPath = "/Account/AccessDenied"; // لو مريض حاول يفتح صفحة دكتور أو أدمن
        options.ExpireTimeSpan = TimeSpan.FromDays(7); // مدة صلاحية تسجيل الدخول (7 أيام)
    });

var app = builder.Build();

// التعامل مع الأخطاء في مرحلة التشغيل
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // مهم جداً عشان ملفات الـ CSS و الـ JS والصور اللي في wwwroot تشتغل

app.UseRouting();

// 4. تفعيل التحقق من الهوية والصلاحيات (لازم UseAuthentication تيجي قبل UseAuthorization)
app.UseAuthentication();
app.UseAuthorization();

// 5. مسار الصفحات الافتراضي في الـ MVC
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();