using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Entities;
using MediCare.DAL.Repositories.Interfaces;

namespace MediCare.BLL.Services.Implementations
{
    public class MedicalRecordService : IMedicalRecordService
    {
        private readonly IUnitOfWork _unitOfWork;

        public MedicalRecordService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<MedicalRecordDto>> GetByPatientIdAsync(int patientId)
        {
            // بنجيب كل الكشوفات السابقة للمريض ده
            var records = await _unitOfWork.MedicalRecords.FindAsync(
                r => r.PatientId == patientId, r => r.Patient.User);

            return records.Select(MapToDto);
        }

        public async Task<MedicalRecordDto?> GetByAppointmentIdAsync(int appointmentId)
        {
            var record = await _unitOfWork.MedicalRecords.FirstOrDefaultAsync(
                r => r.AppointmentId == appointmentId, r => r.Patient.User);

            return record == null ? null : MapToDto(record);
        }

        public async Task<MedicalRecordDto?> GetByIdAsync(int medicalRecordId)
        {
            var record = await _unitOfWork.MedicalRecords.FirstOrDefaultAsync(
                r => r.MedicalRecordId == medicalRecordId, r => r.Patient.User);

            return record == null ? null : MapToDto(record);
        }

        public async Task<MedicalRecordDto> CreateRecordAsync(CreateMedicalRecordDto dto)
        {
            var record = new MedicalRecord
            {
                PatientId = dto.PatientId,
                AppointmentId = dto.AppointmentId,
                ParentRecordId = dto.ParentRecordId,
                BloodType = dto.BloodType,
                Allergies = dto.Allergies,
                ChronicConditions = dto.ChronicConditions,
                Diagnosis = dto.Diagnosis,
                Symptoms = dto.Symptoms,
                Notes = dto.Notes,
                RecordedAt = DateTime.Now
            };

            await _unitOfWork.MedicalRecords.AddAsync(record);

            // بعد ما الدكتور يسجل الكشف، بنغير حالة الميعاد لـ Completed (تم الكشف)
            var appointment = await _unitOfWork.Appointments.GetByIdAsync(dto.AppointmentId);
            if (appointment != null)
            {
                appointment.Status = "Completed";
                _unitOfWork.Appointments.Update(appointment);
            }

            await _unitOfWork.CompleteAsync();

            var created = await _unitOfWork.MedicalRecords.FirstOrDefaultAsync(
                r => r.MedicalRecordId == record.MedicalRecordId, r => r.Patient.User);

            return MapToDto(created!);
        }

        private static MedicalRecordDto MapToDto(MedicalRecord r)
        {
            return new MedicalRecordDto
            {
                MedicalRecordId = r.MedicalRecordId,
                PatientId = r.PatientId,
                PatientName = r.Patient?.User?.FullName ?? "",
                AppointmentId = r.AppointmentId,
                ParentRecordId = r.ParentRecordId,
                BloodType = r.BloodType,
                Allergies = r.Allergies,
                ChronicConditions = r.ChronicConditions,
                Diagnosis = r.Diagnosis,
                Symptoms = r.Symptoms,
                Notes = r.Notes,
                RecordedAt = r.RecordedAt
            };
        }
    }
}