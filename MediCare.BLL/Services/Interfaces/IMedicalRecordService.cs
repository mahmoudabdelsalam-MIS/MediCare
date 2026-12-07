using MediCare.BLL.DTOs;

namespace MediCare.BLL.Services.Interfaces
{
    // العقد الخاص بسجلات الكشف الطبي والتاريخ المرضي للمريض
    public interface IMedicalRecordService
    {
        Task<IEnumerable<MedicalRecordDto>> GetByPatientIdAsync(int patientId);
        Task<MedicalRecordDto?> GetByAppointmentIdAsync(int appointmentId);
        Task<MedicalRecordDto?> GetByIdAsync(int medicalRecordId);
        Task<MedicalRecordDto> CreateRecordAsync(CreateMedicalRecordDto dto);
    }
}