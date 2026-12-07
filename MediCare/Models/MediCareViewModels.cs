using MediCare.BLL.DTOs;
using MediCare.Services;

namespace MediCare.Models
{
    public class HomeIndexViewModel
    {
        public List<DoctorDto> FeaturedDoctors { get; set; } = new();
        public List<SpecializationDto> Specializations { get; set; } = new();
        public List<WorkingHourDto> FeaturedDoctorHours { get; set; } = new();
        public List<PartnerClinicItem> Partners { get; set; } = new();
        public List<FaqItem> Faqs { get; set; } = new();
        public List<TestimonialItem> Testimonials { get; set; } = new();
        public int TotalDoctors { get; set; }
        public int TotalPatients { get; set; }
        public int TotalAppointments { get; set; }
        public int ActiveQueueCount { get; set; }
        public DateOnly NextAvailableDate { get; set; }
    }

    public class DoctorsIndexViewModel
    {
        public List<DoctorDto> Doctors { get; set; } = new();
        public List<SpecializationDto> Specializations { get; set; } = new();
        public string? Search { get; set; }
        public int? SelectedSpecializationId { get; set; }
        public decimal? MaxFee { get; set; }
    }

    public class DoctorDetailsViewModel
    {
        public DoctorDto Doctor { get; set; } = null!;
        public List<WorkingHourDto> WorkingHours { get; set; } = new();
        public List<AppointmentDto> ExistingAppointments { get; set; } = new();
        public List<PatientDto> PatientsForAdmin { get; set; } = new();
        public DateOnly SuggestedDate { get; set; }
    }

    public class AppointmentsIndexViewModel
    {
        public List<AppointmentDto> Appointments { get; set; } = new();
        public string? SelectedStatus { get; set; }
        public string CurrentRole { get; set; } = "Patient";
    }

    public class QueueItemViewModel
    {
        public int TicketId { get; set; }
        public int AppointmentId { get; set; }
        public int QueueNumber { get; set; }
        public string TicketCode => $"Q-{QueueNumber:D3}";
        public string DoctorName { get; set; } = string.Empty;
        public string SpecializationName { get; set; } = string.Empty;
        public string Status { get; set; } = "Waiting";
        public DateTime CheckInTime { get; set; }
        public bool IsCurrentUser { get; set; }
        public int EstimatedWaitMinutes { get; set; }
    }

    public class QueuePageViewModel
    {
        public List<QueueItemViewModel> TodayTickets { get; set; } = new();
        public QueueItemViewModel? MyTicket { get; set; }
        public List<AppointmentDto> TodayPendingCheckIn { get; set; } = new();
    }

    public class MedicalRecordsPageViewModel
    {
        public List<MedicalRecordDto> Records { get; set; } = new();
        public Dictionary<int, List<PrescriptionDto>> PrescriptionsByRecord { get; set; } = new();
        public Dictionary<int, List<TreatmentPlanDto>> PlansByRecord { get; set; } = new();
        public List<PatientDto> Patients { get; set; } = new();
        public int? SelectedPatientId { get; set; }
    }

    public class DoctorWorkspaceViewModel
    {
        public DoctorDto? Doctor { get; set; }
        public List<AppointmentDto> Appointments { get; set; } = new();
        public AppointmentDto? SelectedAppointment { get; set; }
        public int? SelectedPatientId { get; set; }
        public List<MedicalRecordDto> RecentRecords { get; set; } = new();
    }

    public class PrescriptionsPageViewModel
    {
        public List<PrescriptionDto> Prescriptions { get; set; } = new();
        public string PatientName { get; set; } = string.Empty;
    }

    public class TreatmentPlansPageViewModel
    {
        public List<TreatmentPlanDto> Plans { get; set; } = new();
        public List<MedicalRecordDto> AvailableRecords { get; set; } = new();
    }

    public class WorkingHoursPageViewModel
    {
        public DoctorDto? Doctor { get; set; }
        public List<DoctorDto> AllDoctors { get; set; } = new();
        public List<WorkingHourDto> WorkingHours { get; set; } = new();
    }

    public class PatientProfileViewModel
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public PatientDto? Patient { get; set; }
        public List<AppointmentDto> Appointments { get; set; } = new();
        public List<MedicalRecordDto> Records { get; set; } = new();
        public List<PrescriptionDto> Prescriptions { get; set; } = new();
    }

    public class AdminDashboardViewModel
    {
        public List<SpecializationDto> Specializations { get; set; } = new();
        public List<DoctorDto> Doctors { get; set; } = new();
        public List<PatientDto> Patients { get; set; } = new();
        public List<AppointmentDto> Appointments { get; set; } = new();
        public SiteContentData SiteContent { get; set; } = new();
    }
}
