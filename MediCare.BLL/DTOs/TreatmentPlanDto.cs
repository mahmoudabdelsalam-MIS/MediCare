using System.ComponentModel.DataAnnotations;

namespace MediCare.BLL.DTOs
{
    // شكل خطة العلاج اللي بتظهر في ملف المريض
    public class TreatmentPlanDto
    {
        public int TreatmentPlanId { get; set; }
        public int MedicalRecordId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string PlanDescription { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    // البيانات المطلوبة لإنشاء خطة علاج جديدة
    public class CreateTreatmentPlanDto
    {
        [Required]
        public int MedicalRecordId { get; set; }

        [Required]
        public int DoctorId { get; set; }

        [Required]
        public string PlanDescription { get; set; } = string.Empty;

        [Required]
        public DateOnly StartDate { get; set; }

        public DateOnly? EndDate { get; set; }
    }
}