using MediCare.BLL.DTOs;

namespace MediCare.BLL.Services.Interfaces
{
    // العقد الخاص بكل عمليات الدكاترة (عرض، بحث بالتخصص، إضافة دكتور جديد)
    public interface IDoctorService
    {
        Task<IEnumerable<DoctorDto>> GetAllAsync();
        Task<IEnumerable<DoctorDto>> GetBySpecializationAsync(int specializationId);
        Task<DoctorDto?> GetByIdAsync(int id);
        Task<DoctorDto> CreateDoctorAsync(CreateDoctorDto dto);
        Task<bool> ToggleActiveStatusAsync(int doctorId);
    }
}