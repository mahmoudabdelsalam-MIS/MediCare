using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Entities;
using MediCare.DAL.Repositories.Interfaces;

namespace MediCare.BLL.Services.Implementations
{
    public class PrescriptionService : IPrescriptionService
    {
        private readonly IUnitOfWork _unitOfWork;

        public PrescriptionService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<PrescriptionDto>> GetByMedicalRecordIdAsync(int medicalRecordId)
        {
            var prescriptions = await _unitOfWork.Prescriptions.FindAsync(
                p => p.MedicalRecordId == medicalRecordId, p => p.Doctor.User);

            return prescriptions.Select(MapToDto);
        }

        public async Task<IEnumerable<PrescriptionDto>> GetByPatientIdAsync(int patientId)
        {
            // بنجيب كل الروشتات الخاصة بمريض معين عن طريق سجل الكشف بتاعه
            var prescriptions = await _unitOfWork.Prescriptions.FindAsync(
                p => p.MedicalRecord.PatientId == patientId,
                p => p.Doctor.User, p => p.MedicalRecord);

            return prescriptions.Select(MapToDto);
        }

        public async Task<PrescriptionDto> CreatePrescriptionAsync(CreatePrescriptionDto dto)
        {
            var prescription = new Prescription
            {
                MedicalRecordId = dto.MedicalRecordId,
                DoctorId = dto.DoctorId,
                PrescriptionDate = DateOnly.FromDateTime(DateTime.Now),
                MedicationsJson = dto.MedicationsJson,
                Notes = dto.Notes,
                Status = "Active"
            };

            await _unitOfWork.Prescriptions.AddAsync(prescription);
            await _unitOfWork.CompleteAsync();

            var created = await _unitOfWork.Prescriptions.FirstOrDefaultAsync(
                p => p.PrescriptionId == prescription.PrescriptionId, p => p.Doctor.User);

            return MapToDto(created!);
        }

        private static PrescriptionDto MapToDto(Prescription p)
        {
            return new PrescriptionDto
            {
                PrescriptionId = p.PrescriptionId,
                MedicalRecordId = p.MedicalRecordId,
                DoctorName = p.Doctor?.User?.FullName ?? "",
                PrescriptionDate = p.PrescriptionDate,
                MedicationsJson = p.MedicationsJson,
                Notes = p.Notes,
                Status = p.Status
            };
        }
    }
}