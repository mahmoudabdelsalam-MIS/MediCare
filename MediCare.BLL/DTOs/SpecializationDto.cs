using System.ComponentModel.DataAnnotations;

namespace MediCare.BLL.DTOs
{
    // الشكل اللي بنعرض بيه بيانات التخصص للمستخدم
    public class SpecializationDto
    {
        public int SpecializationId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DoctorsCount { get; set; } // عدد الدكاترة في التخصص ده
    }

    // الشكل اللي بنستقبله لما نيجي نضيف أو نعدل تخصص جديد
    public class CreateSpecializationDto
    {
        [Required(ErrorMessage = "اسم التخصص مطلوب")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }
    }
}