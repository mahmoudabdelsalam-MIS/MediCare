using MediCare.BLL.DTOs;

namespace MediCare.BLL.Services.Interfaces
{
    public interface IAuthService
    {
        // تسجيل الدخول والتحقق من كلمة المرور وحالة الحساب
        Task<AuthResponseDto> LoginAsync(LoginDto dto);

        // تسجيل مريض جديد وتشفير كلمة المرور وربطه بملف المريض
        Task<AuthResponseDto> RegisterPatientAsync(CreatePatientDto dto);

        // تفعيل أو إيقاف الحساب
        Task<bool> ToggleAccountStatusAsync(int userId);

        // تعديل حالة الحساب إلى حالة محددة (Active, Suspended, Inactive...)
        Task<bool> UpdateAccountStatusAsync(int userId, string newStatus);

        // جلب بيانات المستخدم الحالية بالمعرف
        Task<AuthResponseDto?> GetUserByIdAsync(int userId);
    }
}
