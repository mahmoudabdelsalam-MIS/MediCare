using MediCare.BLL.DTOs;

namespace MediCare.BLL.Services.Interfaces
{
    // العقد الخاص بالروشتات الطبية والأدوية
    public interface IPrescriptionService
    {
        Task<IEnumerable<PrescriptionDto>> GetByMedicalRecordIdAsync(int medicalRecordId);
        Task<IEnumerable<PrescriptionDto>> GetByPatientIdAsync(int patientId);
        Task<PrescriptionDto> CreatePrescriptionAsync(CreatePrescriptionDto dto);
    }
}