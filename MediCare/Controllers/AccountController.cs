using System.Security.Claims;
using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// تسجيل مريض جديد وتسجيل دخوله تلقائياً بالكوكي
        /// </summary>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] CreatePatientDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var result = await _authService.RegisterPatientAsync(dto);
                await SignInUserAsync(result);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "حدث خطأ غير متوقع أثناء إنشاء الحساب." });
            }
        }

        /// <summary>
        /// تسجيل الدخول بالبريد وكلمة المرور وتعيين الـ Claims وإصدار الـ Cookie
        /// </summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var result = await _authService.LoginAsync(dto);
                await SignInUserAsync(result);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "حدث خطأ غير متوقع أثناء تسجيل الدخول." });
            }
        }

        /// <summary>
        /// تسجيل الخروج وحذف الـ Cookie
        /// </summary>
        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok(new { message = "Logged out successfully" });
        }

        /// <summary>
        /// جلب بيانات المستخدم صاحب الجلسة الحالية من الـ Cookie
        /// </summary>
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "جلسة المستخدم غير صالحة أو منتهية." });
            }

            var currentUser = await _authService.GetUserByIdAsync(userId);
            if (currentUser == null)
            {
                return NotFound(new { message = "لم يتم العثور على بيانات المستخدم." });
            }

            return Ok(currentUser);
        }

        /// <summary>
        /// تفعيل أو إيقاف حساب مستخدم (مخصص للمسؤولين Admin فقط)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpPost("toggle-status/{userId:int}")]
        [HttpPatch("toggle-status/{userId:int}")]
        public async Task<IActionResult> ToggleStatus(int userId)
        {
            var success = await _authService.ToggleAccountStatusAsync(userId);
            if (!success)
            {
                return NotFound(new { message = "المستخدم غير موجود." });
            }

            return Ok(new { message = "تم تعديل حالة الحساب بنجاح." });
        }

        #region Helper Methods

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
            {
                claims.Add(new Claim("DoctorId", user.DoctorId.Value.ToString()));
            }

            if (user.PatientId.HasValue)
            {
                claims.Add(new Claim("PatientId", user.PatientId.Value.ToString()));
            }

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = isPersistent,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7),
                AllowRefresh = true
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                claimsPrincipal,
                authProperties);
        }

        #endregion
    }
}
