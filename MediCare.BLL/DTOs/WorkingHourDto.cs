using System.ComponentModel.DataAnnotations;

namespace MediCare.BLL.DTOs
{
    // مواعيد شغل الدكتور اللي بتظهر للمريض أو الإدارة
    public class WorkingHourDto
    {
        public int WorkingHourId { get; set; }
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string DayOfWeek { get; set; } = string.Empty;
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public int SlotDurationMinutes { get; set; } // مدة الكشف الواحد بالدقايق
    }

    // البيانات اللي بنبعتها عشان نضيف ميعاد عمل جديد للدكتور
    public class CreateWorkingHourDto
    {
        [Required]
        public int DoctorId { get; set; }

        [Required]
        public string DayOfWeek { get; set; } = string.Empty;

        [Required]
        public TimeOnly StartTime { get; set; }

        [Required]
        public TimeOnly EndTime { get; set; }

        [Required, Range(5, 240, ErrorMessage = "مدة الكشف لازم تكون بين 5 و 240 دقيقة.")]
        public int SlotDurationMinutes { get; set; }
    }
}