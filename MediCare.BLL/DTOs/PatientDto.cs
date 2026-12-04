using System.ComponentModel.DataAnnotations;

namespace MediCare.BLL.DTOs
{
    // بيانات المريض اللي بتتعرض في ملفه
    public class PatientDto
    {
        public int PatientId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? Address { get; set; }
        public string? EmergencyContact { get; set; }
    }

    // البيانات المطلوبة لتسجيل مريض جديد
    public class CreatePatientDto
    {
        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(6, ErrorMessage = "كلمة المرور لازم تكون 6 حروف على الأقل.")]
        public string Password { get; set; } = string.Empty;

        public string? Phone { get; set; }

        [Required]
        public DateOnly DateOfBirth { get; set; }

        public string? Gender { get; set; }
        public string? Address { get; set; }
        public string? EmergencyContact { get; set; }
    }
}