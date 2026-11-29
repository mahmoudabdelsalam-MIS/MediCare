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
        public decimal ConsultationFee { get; set; }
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

        [Required]
        public string Password { get; set; } = string.Empty;

        public string? Phone { get; set; }

        [Required]
        public int SpecializationId { get; set; }

        public decimal ConsultationFee { get; set; }
        public int YearsOfExperience { get; set; }
    }
}