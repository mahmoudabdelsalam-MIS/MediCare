using MediCare.BLL.DTOs;

namespace MediCare.BLL.Services.Interfaces
{
    // العقد الخاص بمواعيد عمل الدكاترة في العيادة
    public interface IWorkingHourService
    {
        Task<IEnumerable<WorkingHourDto>> GetByDoctorIdAsync(int doctorId);
        Task<WorkingHourDto> AddWorkingHourAsync(CreateWorkingHourDto dto);
        Task<bool> DeleteWorkingHourAsync(int id);
    }
}