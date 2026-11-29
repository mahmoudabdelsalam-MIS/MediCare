using System.ComponentModel.DataAnnotations;

namespace MediCare.BLL.DTOs
{
    // بيانات تسجيل الدخول
    public class LoginDto
    {
        [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
        [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صالحة")]
        [MaxLength(150, ErrorMessage = "البريد الإلكتروني لا يمكن أن يتجاوز 150 حرفاً")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "كلمة المرور مطلوبة")]
        [MinLength(6, ErrorMessage = "كلمة المرور يجب ألا تقل عن 6 أحرف")]
        public string Password { get; set; } = string.Empty;
    }

    // استجابة المصادقة ومعلومات المستخدم بعد تسجيل الدخول أو التسجيل
    public class AuthResponseDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string AccountStatus { get; set; } = string.Empty;
        public int? DoctorId { get; set; }
        public int? PatientId { get; set; }
    }

    // لتعديل حالة الحساب من الإدارة
    public class UpdateAccountStatusDto
    {
        [Required(ErrorMessage = "معرف المستخدم مطلوب")]
        public int UserId { get; set; }

        [Required(ErrorMessage = "حالة الحساب الجديدة مطلوبة")]
        public string Status { get; set; } = string.Empty;
    }
}
