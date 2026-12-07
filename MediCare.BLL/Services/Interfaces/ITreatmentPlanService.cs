using MediCare.BLL.DTOs;

namespace MediCare.BLL.Services.Interfaces
{
    // العقد الخاص بخطط العلاج والمتابعة الطويلة للمرضى
    public interface ITreatmentPlanService
    {
        Task<IEnumerable<TreatmentPlanDto>> GetByMedicalRecordIdAsync(int medicalRecordId);
        Task<TreatmentPlanDto> CreatePlanAsync(CreateTreatmentPlanDto dto);
        Task<TreatmentPlanDto?> GetByIdAsync(int planId);
        Task<bool> CompletePlanAsync(int planId); // تحديد إن خطة العلاج خلصت بنجاح
    }
}