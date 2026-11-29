using System.ComponentModel.DataAnnotations;

namespace MediCare.BLL.DTOs
{
    // شكل الروشتة لما تتعرض للمريض أو الدكتور
    public class PrescriptionDto
    {
        public int PrescriptionId { get; set; }
        public int MedicalRecordId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public DateOnly PrescriptionDate { get; set; }
        public string MedicationsJson { get; set; } = string.Empty; // قائمة الأدوية وجرعاتها
        public string? Notes { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    // البيانات المطلوبة عشان الدكتور يكتب روشتة جديدة
    public class CreatePrescriptionDto
    {
        [Required]
        public int MedicalRecordId { get; set; }

        [Required]
        public int DoctorId { get; set; }

        [Required]
        public string MedicationsJson { get; set; } = string.Empty;

        public string? Notes { get; set; }
    }
}