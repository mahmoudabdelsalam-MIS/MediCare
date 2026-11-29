using MediCare.BLL.DTOs;

namespace MediCare.BLL.Services.Interfaces
{
    // العقد الخاص بعمليات المرضى
    public interface IPatientService
    {
        Task<IEnumerable<PatientDto>> GetAllAsync();
        Task<PatientDto?> GetByIdAsync(int id);
        Task<PatientDto> CreatePatientAsync(CreatePatientDto dto);
    }
}