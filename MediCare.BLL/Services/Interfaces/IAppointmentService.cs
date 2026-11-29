using MediCare.BLL.DTOs;

namespace MediCare.BLL.Services.Interfaces
{
    // العقد الخاص بحجز المواعيد وإدارة طابور الانتظار في العيادة
    public interface IAppointmentService
    {
        Task<IEnumerable<AppointmentDto>> GetAllAsync();
        Task<IEnumerable<AppointmentDto>> GetByDoctorIdAsync(int doctorId);
        Task<IEnumerable<AppointmentDto>> GetByPatientIdAsync(int patientId);
        Task<AppointmentDto> BookAppointmentAsync(CreateAppointmentDto dto);
        Task<bool> CancelAppointmentAsync(int appointmentId);
        Task<int> CheckInAndGenerateTicketAsync(int appointmentId); // تسجيل حضور المريض وقطع تذكرة دور
    }
}