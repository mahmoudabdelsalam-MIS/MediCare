using System.ComponentModel.DataAnnotations;

namespace MediCare.BLL.DTOs
{
    // تفاصيل الكشف الطبي اللي بتظهر في ملف المريض
    public class MedicalRecordDto
    {
        public int MedicalRecordId { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int AppointmentId { get; set; }
        public int? ParentRecordId { get; set; } // لو ده كشف استشارة/متابعة بيبقى مربوط بالكشف الأصلي
        public string? BloodType { get; set; }
        public string? Allergies { get; set; }
        public string? ChronicConditions { get; set; }
        public string? Diagnosis { get; set; }
        public string? Symptoms { get; set; }
        public string? Notes { get; set; }
        public DateTime RecordedAt { get; set; }
    }

    // البيانات اللي الدكتور بيكتبها وقت الكشف
    public class CreateMedicalRecordDto
    {
        [Required]
        public int PatientId { get; set; }

        [Required]
        public int AppointmentId { get; set; }

        public int? ParentRecordId { get; set; }
        public string? BloodType { get; set; }
        public string? Allergies { get; set; }
        public string? ChronicConditions { get; set; }
        public string? Diagnosis { get; set; }
        public string? Symptoms { get; set; }
        public string? Notes { get; set; }
    }
}