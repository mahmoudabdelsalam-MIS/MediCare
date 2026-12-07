using MediCare.BLL.DTOs;
using MediCare.BLL.Helpers;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Entities;
using MediCare.DAL.Repositories.Interfaces;

namespace MediCare.BLL.Services.Implementations
{
    public class DoctorService : IDoctorService
    {
        private readonly IUnitOfWork _unitOfWork;

        public DoctorService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<DoctorDto>> GetAllAsync()
        {
            // بنجيب الدكاترة ومعاهم بيانات اليوزر والتخصص عشان نعرض الاسم والتخصص
            var doctors = await _unitOfWork.Doctors.GetAllAsync(d => d.User, d => d.Specialization);

            return doctors.Select(d => new DoctorDto
            {
                DoctorId = d.DoctorId,
                FullName = d.User.FullName,
                Email = d.User.Email,
                Phone = d.User.Phone,
                SpecializationName = d.Specialization.Name,
                ConsultationFee = d.ConsultationFee,
                YearsOfExperience = d.YearsOfExperience,
                IsActive = d.IsActive
            });
        }

        public async Task<IEnumerable<DoctorDto>> GetBySpecializationAsync(int specializationId)
        {
            var doctors = await _unitOfWork.Doctors.FindAsync(
                d => d.SpecializationId == specializationId && d.IsActive,
                d => d.User, d => d.Specialization);

            return doctors.Select(d => new DoctorDto
            {
                DoctorId = d.DoctorId,
                FullName = d.User.FullName,
                Email = d.User.Email,
                Phone = d.User.Phone,
                SpecializationName = d.Specialization.Name,
                ConsultationFee = d.ConsultationFee,
                YearsOfExperience = d.YearsOfExperience,
                IsActive = d.IsActive
            });
        }

        public async Task<DoctorDto?> GetByIdAsync(int id)
        {
            var doctor = await _unitOfWork.Doctors.FirstOrDefaultAsync(
                d => d.DoctorId == id, d => d.User, d => d.Specialization);

            if (doctor == null) return null;

            return new DoctorDto
            {
                DoctorId = doctor.DoctorId,
                FullName = doctor.User.FullName,
                Email = doctor.User.Email,
                Phone = doctor.User.Phone,
                SpecializationName = doctor.Specialization.Name,
                ConsultationFee = doctor.ConsultationFee,
                YearsOfExperience = doctor.YearsOfExperience,
                IsActive = doctor.IsActive
            };
        }

        public async Task<DoctorDto> CreateDoctorAsync(CreateDoctorDto dto)
        {
            if (dto.ConsultationFee < 50 || dto.ConsultationFee > 1000)
                throw new Exception("سعر الكشف يجب أن يكون بين 50 و 1000 جنيه كحد أقصى.");

            if (dto.YearsOfExperience < 0 || dto.YearsOfExperience > 60)
                throw new Exception("سنوات الخبرة يجب أن تكون بين 0 و 60 سنة.");

            // الأول نتأكد إن الإيميل مش متسجل قبل كده
            var existingUser = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (existingUser != null)
                throw new Exception("الإيميل ده متسجل قبل كده في النظام.");

            // نتأكد إن التخصص موجود قبل ما نعمل حساب (عشان ما نسيبهوش يتيم لو التخصص غلط)
            var specialization = await _unitOfWork.Specializations.GetByIdAsync(dto.SpecializationId);
            if (specialization == null)
                throw new Exception("التخصص المختار مش موجود.");

            // بنكريت حساب اليوزر الأول
            var user = new ApplicationUser
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = PasswordHasher.HashPassword(dto.Password),
                Phone = dto.Phone,
                Role = "Doctor",
                AccountStatus = "Active",
                CreatedAt = DateTime.Now
            };

            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.CompleteAsync(); // بنحفظ عشان ناخد الـ UserId الجديد

            // بعدين بنربط اليوزر ده بملف الدكتور
            var doctor = new Doctor
            {
                UserId = user.UserId,
                SpecializationId = dto.SpecializationId,
                ConsultationFee = dto.ConsultationFee,
                YearsOfExperience = dto.YearsOfExperience,
                IsActive = true
            };

            await _unitOfWork.Doctors.AddAsync(doctor);
            await _unitOfWork.CompleteAsync();

            var spec = specialization;

            return new DoctorDto
            {
                DoctorId = doctor.DoctorId,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                SpecializationName = spec?.Name ?? "",
                ConsultationFee = doctor.ConsultationFee,
                YearsOfExperience = doctor.YearsOfExperience,
                IsActive = doctor.IsActive
            };
        }

        public async Task<bool> ToggleActiveStatusAsync(int doctorId)
        {
            var doctor = await _unitOfWork.Doctors.FirstOrDefaultAsync(d => d.DoctorId == doctorId, d => d.User);
            if (doctor == null) return false;

            // بنعكس حالة الدكتور (لو شغال نوقفه، ولو موقوف نشغله)
            doctor.IsActive = !doctor.IsActive;

            // بنوقف/بنشغل حساب المستخدم كمان عشان الإيقاف يبقى حقيقي
            if (doctor.User != null)
            {
                doctor.User.AccountStatus = doctor.IsActive ? "Active" : "Inactive";
                _unitOfWork.Users.Update(doctor.User);
            }

            _unitOfWork.Doctors.Update(doctor);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}