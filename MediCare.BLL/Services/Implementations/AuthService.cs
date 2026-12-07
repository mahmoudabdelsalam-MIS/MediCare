using MediCare.BLL.DTOs;
using MediCare.BLL.Helpers;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Entities;
using MediCare.DAL.Repositories.Interfaces;

namespace MediCare.BLL.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AuthService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            // البحث عن المستخدم بالإيميل مع تضمين جدول الدكتور والمريض إذا وجدا
            var user = await _unitOfWork.Users.FirstOrDefaultAsync(
                u => u.Email == dto.Email,
                u => u.Doctor!,
                u => u.Patient!);

            if (user == null)
            {
                throw new UnauthorizedAccessException("البريد الإلكتروني أو كلمة المرور غير صحيحة.");
            }

            // مطابقة كلمة المرور باستخدام خوارزمية التشفير
            if (!PasswordHasher.VerifyPassword(dto.Password, user.PasswordHash))
            {
                throw new UnauthorizedAccessException("البريد الإلكتروني أو كلمة المرور غير صحيحة.");
            }

            // التأكد من أن الحساب نشط
            if (!string.Equals(user.AccountStatus, "Active", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("هذا الحساب موقوف أو غير نشط. يرجى التواصل مع إدارة النظام.");
            }

            return new AuthResponseDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                AccountStatus = user.AccountStatus,
                DoctorId = user.Doctor?.DoctorId,
                PatientId = user.Patient?.PatientId
            };
        }

        public async Task<AuthResponseDto> RegisterPatientAsync(CreatePatientDto dto)
        {
            // تاريخ الميلاد لازم يكون تاريخ حقيقي في الماضي
            if (dto.DateOfBirth == default || dto.DateOfBirth >= DateOnly.FromDateTime(DateTime.Today))
            {
                throw new InvalidOperationException("تاريخ الميلاد غير صحيح. لازم يكون تاريخ في الماضي.");
            }

            // التحقق من عدم تكرار البريد الإلكتروني
            var existingUser = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (existingUser != null)
            {
                throw new InvalidOperationException("البريد الإلكتروني مسجل بالفعل لمستخدم آخر.");
            }

            // إنشاء كيان المستخدم بتشفير كلمة المرور وبدور Patient وحالة Active
            var user = new ApplicationUser
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = PasswordHasher.HashPassword(dto.Password),
                Phone = dto.Phone,
                Role = "Patient",
                AccountStatus = "Active",
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.CompleteAsync(); // للحصول على UserId المولد

            // إنشاء سجل المريض وربطه بالمستخدم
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

            return new AuthResponseDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                AccountStatus = user.AccountStatus,
                PatientId = patient.PatientId
            };
        }

        public async Task<bool> ToggleAccountStatusAsync(int userId)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null) return false;

            user.AccountStatus = string.Equals(user.AccountStatus, "Active", StringComparison.OrdinalIgnoreCase)
                ? "Inactive"
                : "Active";

            _unitOfWork.Users.Update(user);

            // لو المستخدم ده دكتور، بنوقف/بنشغل بروفايل الدكتور معاه عشان الحالتين ما يتناقضوش
            var doctor = await _unitOfWork.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
            if (doctor != null)
            {
                doctor.IsActive = string.Equals(user.AccountStatus, "Active", StringComparison.OrdinalIgnoreCase);
                _unitOfWork.Doctors.Update(doctor);
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> UpdateAccountStatusAsync(int userId, string newStatus)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null) return false;

            user.AccountStatus = newStatus;
            _unitOfWork.Users.Update(user);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<AuthResponseDto?> GetUserByIdAsync(int userId)
        {
            var user = await _unitOfWork.Users.FirstOrDefaultAsync(
                u => u.UserId == userId,
                u => u.Doctor!,
                u => u.Patient!);

            if (user == null) return null;

            return new AuthResponseDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                AccountStatus = user.AccountStatus,
                DoctorId = user.Doctor?.DoctorId,
                PatientId = user.Patient?.PatientId
            };
        }
    }
}
