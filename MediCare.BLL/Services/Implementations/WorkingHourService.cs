using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Entities;
using MediCare.DAL.Repositories.Interfaces;

namespace MediCare.BLL.Services.Implementations
{
    public class WorkingHourService : IWorkingHourService
    {
        private readonly IUnitOfWork _unitOfWork;

        public WorkingHourService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<WorkingHourDto>> GetByDoctorIdAsync(int doctorId)
        {
            // بنجيب مواعيد شغل دكتور معين ومعاها اسمه
            var hours = await _unitOfWork.WorkingHours.FindAsync(
                w => w.DoctorId == doctorId, w => w.Doctor.User);

            return hours.Select(w => new WorkingHourDto
            {
                WorkingHourId = w.WorkingHourId,
                DoctorId = w.DoctorId,
                DoctorName = w.Doctor?.User?.FullName ?? "",
                DayOfWeek = w.DayOfWeek,
                StartTime = w.StartTime,
                EndTime = w.EndTime,
                SlotDurationMinutes = w.SlotDurationMinutes
            });
        }

        public async Task<WorkingHourDto> AddWorkingHourAsync(CreateWorkingHourDto dto)
        {
            // نتأكد إن وقت النهاية بعد وقت البداية
            if (dto.EndTime <= dto.StartTime)
                throw new Exception("وقت نهاية الشيفت لازم يكون بعد وقت البداية.");

            // اليوم لازم يكون اسم يوم صح
            var days = new[] { "Saturday", "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };
            if (string.IsNullOrWhiteSpace(dto.DayOfWeek) || !days.Contains(dto.DayOfWeek.Trim()))
                throw new Exception("اليوم لازم يكون مكتوب بالإنجليزي: Saturday, Sunday, Monday...");

            dto.DayOfWeek = dto.DayOfWeek.Trim();

            // مدة الكشف لازم تكون منطقية
            if (dto.SlotDurationMinutes < 5 || dto.SlotDurationMinutes > 240)
                throw new Exception("مدة الكشف لازم تكون بين 5 و 240 دقيقة.");

            // الدكتور لازم يكون موجود
            var doctorExists = await _unitOfWork.Doctors.FirstOrDefaultAsync(d => d.DoctorId == dto.DoctorId);
            if (doctorExists == null)
                throw new Exception("الدكتور ده مش موجود.");

            // مفيش شيفتين متداخلين في نفس اليوم
            var sameDay = await _unitOfWork.WorkingHours.FindAsync(w =>
                w.DoctorId == dto.DoctorId && w.DayOfWeek == dto.DayOfWeek);

            if (sameDay.Any(w => dto.StartTime < w.EndTime && dto.EndTime > w.StartTime))
                throw new Exception("في شيفت تاني للدكتور في نفس اليوم والوقت ده.");

            var workingHour = new WorkingHour
            {
                DoctorId = dto.DoctorId,
                DayOfWeek = dto.DayOfWeek,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                SlotDurationMinutes = dto.SlotDurationMinutes
            };

            await _unitOfWork.WorkingHours.AddAsync(workingHour);
            await _unitOfWork.CompleteAsync();

            var doctor = await _unitOfWork.Doctors.FirstOrDefaultAsync(
                d => d.DoctorId == dto.DoctorId, d => d.User);

            return new WorkingHourDto
            {
                WorkingHourId = workingHour.WorkingHourId,
                DoctorId = workingHour.DoctorId,
                DoctorName = doctor?.User?.FullName ?? "",
                DayOfWeek = workingHour.DayOfWeek,
                StartTime = workingHour.StartTime,
                EndTime = workingHour.EndTime,
                SlotDurationMinutes = workingHour.SlotDurationMinutes
            };
        }

        public async Task<bool> DeleteWorkingHourAsync(int id)
        {
            var hour = await _unitOfWork.WorkingHours.GetByIdAsync(id);
            if (hour == null) return false;

            _unitOfWork.WorkingHours.Delete(hour);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}