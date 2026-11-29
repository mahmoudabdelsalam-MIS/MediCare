using MediCare.BLL.DTOs;

namespace MediCare.BLL.Services.Interfaces
{
    // العقد اللي بيحدد العمليات اللي هنعملها على التخصصات الطبية
    public interface ISpecializationService
    {
        Task<IEnumerable<SpecializationDto>> GetAllAsync();
        Task<SpecializationDto?> GetByIdAsync(int id);
        Task<SpecializationDto> CreateAsync(CreateSpecializationDto dto);
        Task<bool> UpdateAsync(int id, CreateSpecializationDto dto);
        Task<bool> DeleteAsync(int id);
    }
}