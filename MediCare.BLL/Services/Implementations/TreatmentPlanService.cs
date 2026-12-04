using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Entities;
using MediCare.DAL.Repositories.Interfaces;

namespace MediCare.BLL.Services.Implementations
{
    public class TreatmentPlanService : ITreatmentPlanService
    {
        private readonly IUnitOfWork _unitOfWork;

        public TreatmentPlanService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<TreatmentPlanDto>> GetByMedicalRecordIdAsync(int medicalRecordId)
        {
            var plans = await _unitOfWork.TreatmentPlans.FindAsync(
                t => t.MedicalRecordId == medicalRecordId, t => t.Doctor.User);

            return plans.Select(MapToDto);
        }

        public async Task<TreatmentPlanDto> CreatePlanAsync(CreateTreatmentPlanDto dto)
        {
            var plan = new TreatmentPlan
            {
                MedicalRecordId = dto.MedicalRecordId,
                DoctorId = dto.DoctorId,
                PlanDescription = dto.PlanDescription,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Status = "Active",
                CreatedAt = DateTime.Now
            };

            await _unitOfWork.TreatmentPlans.AddAsync(plan);
            await _unitOfWork.CompleteAsync();

            var created = await _unitOfWork.TreatmentPlans.FirstOrDefaultAsync(
                t => t.TreatmentPlanId == plan.TreatmentPlanId, t => t.Doctor.User);

            return MapToDto(created!);
        }

        public async Task<TreatmentPlanDto?> GetByIdAsync(int planId)
        {
            var plan = await _unitOfWork.TreatmentPlans.FirstOrDefaultAsync(
                t => t.TreatmentPlanId == planId, t => t.Doctor.User);

            return plan == null ? null : MapToDto(plan);
        }

        public async Task<bool> CompletePlanAsync(int planId)
        {
            var plan = await _unitOfWork.TreatmentPlans.GetByIdAsync(planId);
            if (plan == null) return false;

            plan.Status = "Completed";
            _unitOfWork.TreatmentPlans.Update(plan);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        private static TreatmentPlanDto MapToDto(TreatmentPlan t)
        {
            return new TreatmentPlanDto
            {
                TreatmentPlanId = t.TreatmentPlanId,
                MedicalRecordId = t.MedicalRecordId,
                DoctorName = t.Doctor?.User?.FullName ?? "",
                PlanDescription = t.PlanDescription,
                StartDate = t.StartDate,
                EndDate = t.EndDate,
                Status = t.Status
            };
        }
    }
}