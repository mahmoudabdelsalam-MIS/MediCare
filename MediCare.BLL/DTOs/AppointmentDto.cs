using System.ComponentModel.DataAnnotations;

namespace MediCare.BLL.DTOs
{
    // تفاصيل الحجز اللي بتظهر للمريض أو الدكتور أو موظف الاستقبال
    public class AppointmentDto
    {
        public int AppointmentId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string SpecializationName { get; set; } = string.Empty;
        public DateOnly AppointmentDate { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? QueueNumber { get; set; } // رقم دوره في الطابور لو عمل Check-In
    }

    // البيانات المطلوبة لحجز ميعاد جديد
    public class CreateAppointmentDto
    {
        [Required]
        public int PatientId { get; set; }

        [Required]
        public int DoctorId { get; set; }

        [Required]
        public DateOnly AppointmentDate { get; set; }

        [Required]
        public TimeOnly StartTime { get; set; }

        [Required]
        public TimeOnly EndTime { get; set; }
    }
}