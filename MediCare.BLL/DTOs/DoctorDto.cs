using System.ComponentModel.DataAnnotations;

namespace MediCare.BLL.DTOs
{
    // بيانات الدكتور اللي بتظهر في القوائم والصفحات
    public class DoctorDto
    {
        public int DoctorId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string SpecializationName { get; set; } = string.Empty;
        [Range(50, 1000, ErrorMessage = "سعر الكشف يجب أن يكون بين 50 و 1000 جنيه.")]
        public decimal ConsultationFee { get; set; }

        [Range(0, 60, ErrorMessage = "سنين الخبرة لازم تكون بين 0 و 60.")]
        public int YearsOfExperience { get; set; }
        public bool IsActive { get; set; }
    }

    // البيانات المطلوبة عشان نسجل دكتور جديد في النظام
    public class CreateDoctorDto
    {
        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(6, ErrorMessage = "كلمة المرور لازم تكون 6 حروف على الأقل.")]
        public string Password { get; set; } = string.Empty;

        public string? Phone { get; set; }

        [Required]
        public int SpecializationId { get; set; }

        [Range(50, 1000, ErrorMessage = "سعر الكشف يجب أن يكون بين 50 و 1000 جنيه.")]
        public decimal ConsultationFee { get; set; }

        [Range(0, 60, ErrorMessage = "سنين الخبرة لازم تكون بين 0 و 60.")]
        public int YearsOfExperience { get; set; }
    }
}