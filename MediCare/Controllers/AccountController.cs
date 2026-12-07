using System.Security.Claims;
using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;

        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectByRole();
            }
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto dto, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
            {
                TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                    ?? "يرجى إدخال البريد الإلكتروني وكلمة المرور بشكل صحيح.";
                return View(dto);
            }

            try
            {
                var result = await _authService.LoginAsync(dto);
                await SignInUserAsync(result);
                TempData["Success"] = $"أهلاً بك يا {result.FullName}! تم تسجيل الدخول بنجاح.";

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return RedirectByRole(result.Role);
            }
            catch (UnauthorizedAccessException ex)
            {
                TempData["Error"] = ex.Message;
                return View(dto);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return View(dto);
            }
            catch (Exception)
            {
                TempData["Error"] = "حدث خطأ غير متوقع أثناء تسجيل الدخول.";
                return View(dto);
            }
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return View(new CreatePatientDto { DateOfBirth = new DateOnly(1998, 1, 1) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(CreatePatientDto dto)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                    ?? "يرجى التأكد من إدخال جميع الحقول المطلوبة بشكل صحيح.";
                return View(dto);
            }

            try
            {
                var result = await _authService.RegisterPatientAsync(dto);
                await SignInUserAsync(result);
                TempData["Success"] = $"تم إنشاء حسابك بنجاح يا {result.FullName}!";
                return RedirectToAction("Index", "Home");
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return View(dto);
            }
            catch (Exception)
            {
                TempData["Error"] = "حدث خطأ غير متوقع أثناء إنشاء الحساب.";
                return View(dto);
            }
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "تم تسجيل الخروج بنجاح.";
            return RedirectToAction(nameof(Login));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int userId)
        {
            var success = await _authService.ToggleAccountStatusAsync(userId);
            TempData[success ? "Success" : "Error"] = success ? "تم تعديل حالة الحساب بنجاح." : "المستخدم غير موجود.";
            return RedirectToAction("Index", "Specializations");
        }

        #region Helpers

        private IActionResult RedirectByRole(string? role = null)
        {
            var r = role ?? User.FindFirstValue(ClaimTypes.Role);
            return r switch
            {
                "Admin" => RedirectToAction("Index", "Specializations"),
                "Doctor" => RedirectToAction("Workspace", "MedicalRecords"),
                "Receptionist" => RedirectToAction("QueueDesk", "Appointments"),
                _ => RedirectToAction("Index", "Home")
            };
        }

        private async Task SignInUserAsync(AuthResponseDto user, bool isPersistent = true)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("AccountStatus", user.AccountStatus)
            };

            if (user.DoctorId.HasValue)
                claims.Add(new Claim("DoctorId", user.DoctorId.Value.ToString()));

            if (user.PatientId.HasValue)
                claims.Add(new Claim("PatientId", user.PatientId.Value.ToString()));

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                claimsPrincipal,
                new AuthenticationProperties
                {
                    IsPersistent = isPersistent,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7),
                    AllowRefresh = true
                });
        }

        #endregion
    }
}
