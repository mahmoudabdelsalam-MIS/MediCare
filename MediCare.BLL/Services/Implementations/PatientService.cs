using MediCare.BLL.DTOs;
using MediCare.BLL.Helpers;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Entities;
using MediCare.DAL.Repositories.Interfaces;

namespace MediCare.BLL.Services.Implementations
{
    public class PatientService : IPatientService
    {
        private readonly IUnitOfWork _unitOfWork;

        public PatientService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<PatientDto>> GetAllAsync()
        {
            var patients = await _unitOfWork.Patients.GetAllAsync(p => p.User);

            return patients.Select(p => new PatientDto
            {
                PatientId = p.PatientId,
                FullName = p.User.FullName,
                Email = p.User.Email,
                Phone = p.User.Phone,
                DateOfBirth = p.DateOfBirth,
                Gender = p.Gender,
                Address = p.Address,
                EmergencyContact = p.EmergencyContact
            });
        }

        public async Task<PatientDto?> GetByIdAsync(int id)
        {
            var patient = await _unitOfWork.Patients.FirstOrDefaultAsync(
                p => p.PatientId == id, p => p.User);

            if (patient == null) return null;

            return new PatientDto
            {
                PatientId = patient.PatientId,
                FullName = patient.User.FullName,
                Email = patient.User.Email,
                Phone = patient.User.Phone,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                Address = patient.Address,
                EmergencyContact = patient.EmergencyContact
            };
        }

        public async Task<PatientDto> CreatePatientAsync(CreatePatientDto dto)
        {
            var existingUser = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (existingUser != null)
                throw new Exception("الإيميل ده متسجل لمستخدم تاني.");

            if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
                throw new Exception("كلمة المرور لازم تكون 6 حروف على الأقل.");

            if (dto.DateOfBirth >= DateOnly.FromDateTime(DateTime.Today))
                throw new Exception("تاريخ الميلاد لازم يكون تاريخ صح في الماضي.");

            var user = new ApplicationUser
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = PasswordHasher.HashPassword(dto.Password),
                Phone = dto.Phone,
                Role = "Patient",
                AccountStatus = "Active",
                CreatedAt = DateTime.Now
            };

            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.CompleteAsync();

            var patient = new Patient
            {
                UserId = user.UserId,
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                Address = dto.Address,
                EmergencyContact = dto.EmergencyContact
            };

            await _unitOfWork.Patients.AddAsync(patient);
            await _unitOfWork.CompleteAsync();

            return new PatientDto
            {
                PatientId = patient.PatientId,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                Address = patient.Address,
                EmergencyContact = patient.EmergencyContact
            };
        }
    }
}