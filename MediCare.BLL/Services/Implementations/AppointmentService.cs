using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Entities;
using MediCare.DAL.Repositories.Interfaces;

namespace MediCare.BLL.Services.Implementations
{
    public class AppointmentService : IAppointmentService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AppointmentService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<AppointmentDto>> GetAllAsync()
        {
            var appointments = await _unitOfWork.Appointments.GetAllAsync(
                a => a.Patient.User,
                a => a.Doctor.User,
                a => a.Doctor.Specialization,
                a => a.QueueTicket!);

            return appointments.Select(MapToDto);
        }

        public async Task<IEnumerable<AppointmentDto>> GetByDoctorIdAsync(int doctorId)
        {
            var appointments = await _unitOfWork.Appointments.FindAsync(
                a => a.DoctorId == doctorId,
                a => a.Patient.User,
                a => a.Doctor.User,
                a => a.Doctor.Specialization,
                a => a.QueueTicket!);

            return appointments.Select(MapToDto);
        }

        public async Task<IEnumerable<AppointmentDto>> GetByPatientIdAsync(int patientId)
        {
            var appointments = await _unitOfWork.Appointments.FindAsync(
                a => a.PatientId == patientId,
                a => a.Patient.User,
                a => a.Doctor.User,
                a => a.Doctor.Specialization,
                a => a.QueueTicket!);

            return appointments.Select(MapToDto);
        }

        public async Task<AppointmentDto> BookAppointmentAsync(CreateAppointmentDto dto)
        {
            // 1. المريض لازم يكون موجود
            var patient = await _unitOfWork.Patients.FirstOrDefaultAsync(p => p.PatientId == dto.PatientId);
            if (patient == null)
                throw new Exception("المريض ده مش موجود.");

            // 2. الدكتور لازم يكون موجود وحسابه نشط
            var doctor = await _unitOfWork.Doctors.FirstOrDefaultAsync(
                d => d.DoctorId == dto.DoctorId,
                d => d.User,
                d => d.WorkingHours);

            if (doctor == null)
                throw new Exception("الدكتور ده مش موجود.");

            if (!doctor.IsActive || !string.Equals(doctor.User.AccountStatus, "Active", StringComparison.OrdinalIgnoreCase))
                throw new Exception("الدكتور ده مش متاح للحجز حاليًا.");

            // 3. وقت النهاية لازم يكون بعد وقت البداية
            if (dto.EndTime <= dto.StartTime)
                throw new Exception("وقت نهاية الحجز لازم يكون بعد وقت البداية.");

            // 4. مينفعش نحجز في الماضي
            if (dto.AppointmentDate.ToDateTime(dto.StartTime) <= DateTime.Now)
                throw new Exception("مينفعش تحجز ميعاد في الماضي.");

            // 5. الميعاد لازم يكون جوه مواعيد عمل الدكتور
            var dayName = dto.AppointmentDate.DayOfWeek.ToString();
            var shift = doctor.WorkingHours.FirstOrDefault(w =>
                string.Equals(w.DayOfWeek, dayName, StringComparison.OrdinalIgnoreCase));

            if (shift == null)
                throw new Exception("الدكتور مش عنده مواعيد عمل في اليوم ده.");

            if (dto.StartTime < shift.StartTime || dto.EndTime > shift.EndTime)
                throw new Exception("الميعاد ده بره مواعيد عمل الدكتور.");

            // 6. مدة الكشف لازم تكون من مضاعفات مدة الجلسة
            var durationMinutes = (dto.EndTime - dto.StartTime).TotalMinutes;
            if (shift.SlotDurationMinutes > 0 && durationMinutes % shift.SlotDurationMinutes != 0)
                throw new Exception("مدة الكشف لازم تكون " + shift.SlotDurationMinutes + " دقيقة أو مضاعفاتها.");

            // 7. مفيش تعارض عند نفس الدكتور
            var doctorOverlap = await _unitOfWork.Appointments.FindAsync(a =>
                a.DoctorId == dto.DoctorId &&
                a.AppointmentDate == dto.AppointmentDate &&
                a.Status != "Cancelled" &&
                dto.StartTime < a.EndTime &&
                dto.EndTime > a.StartTime);

            if (doctorOverlap.Any())
                throw new Exception("الميعاد ده محجوز بالفعل عند الدكتور، اختار وقت تاني.");

            // 8. نفس المريض ميحجزش مرتين في نفس الوقت
            var patientOverlap = await _unitOfWork.Appointments.FindAsync(a =>
                a.PatientId == dto.PatientId &&
                a.AppointmentDate == dto.AppointmentDate &&
                a.Status != "Cancelled" &&
                dto.StartTime < a.EndTime &&
                dto.EndTime > a.StartTime);

            if (patientOverlap.Any())
                throw new Exception("عندك حجز تاني في نفس الوقت ده.");

            var appointment = new Appointment
            {
                PatientId = dto.PatientId,
                DoctorId = dto.DoctorId,
                AppointmentDate = dto.AppointmentDate,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                Status = "Scheduled"
            };

            await _unitOfWork.Appointments.AddAsync(appointment);
            await _unitOfWork.CompleteAsync();

            var created = await _unitOfWork.Appointments.FirstOrDefaultAsync(
                a => a.AppointmentId == appointment.AppointmentId,
                a => a.Patient.User,
                a => a.Doctor.User,
                a => a.Doctor.Specialization,
                a => a.QueueTicket!);

            return MapToDto(created!);
        }

        public async Task<bool> CancelAppointmentAsync(int appointmentId)
        {
            var appointment = await _unitOfWork.Appointments.FirstOrDefaultAsync(
                a => a.AppointmentId == appointmentId,
                a => a.QueueTicket!);

            if (appointment == null) return false;

            if (string.Equals(appointment.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                throw new Exception("الحجز ده ملغي بالفعل.");

            if (string.Equals(appointment.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                throw new Exception("مينفعش تلغي حجز تم الكشف فيه.");

            if (string.Equals(appointment.Status, "CheckedIn", StringComparison.OrdinalIgnoreCase))
                throw new Exception("المريض عملك Check-In بالفعل، مينفعش تلغي الحجز دلوقتي.");

            appointment.Status = "Cancelled";

            // لو الحجز كان طلع له تذكرة دور، بنلغيها كمان
            if (appointment.QueueTicket != null)
            {
                appointment.QueueTicket.Status = "Cancelled";
                _unitOfWork.QueueTickets.Update(appointment.QueueTicket);
            }

            _unitOfWork.Appointments.Update(appointment);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<int> CheckInAndGenerateTicketAsync(int appointmentId)
        {
            // لما المريض يوصل العيادة بنعمله Check-In ونطلعله رقم دور في الطابور
            var appointment = await _unitOfWork.Appointments.FirstOrDefaultAsync(
                a => a.AppointmentId == appointmentId,
                a => a.QueueTicket!,
                a => a.Doctor);

            if (appointment == null)
                throw new Exception("الحجز ده مش موجود.");

            if (string.Equals(appointment.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                throw new Exception("مينفعش تعمل Check-In لحجز ملغي.");

            if (string.Equals(appointment.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                throw new Exception("الحجز ده اتكشف خلاص.");

            // لو قطع تذكرة قبل كده نرجع نفس الرقم
            if (appointment.QueueTicket != null)
                return appointment.QueueTicket.QueueNumber;

            // الـ Check-In بيتعمل في يوم الحجز بس
            if (appointment.AppointmentDate != DateOnly.FromDateTime(DateTime.Today))
                throw new Exception("الـ Check-In بيتعمل في يوم الحجز بس.");

            // بنقفل على الداتابيز في Transaction عشان رقمين ما ياخدوش نفس الرقم في نفس اللحظة
            await using var transaction = await _unitOfWork.BeginTransactionAsync();

            var dayTickets = await _unitOfWork.QueueTickets.FindAsync(t =>
                t.Appointment.DoctorId == appointment.DoctorId &&
                t.Appointment.AppointmentDate == appointment.AppointmentDate);

            int nextNumber = dayTickets.Any() ? dayTickets.Max(t => t.QueueNumber) + 1 : 1;

            var ticket = new QueueTicket
            {
                AppointmentId = appointmentId,
                QueueNumber = nextNumber,
                Status = "Waiting",
                CheckInTime = DateTime.Now
            };

            appointment.Status = "CheckedIn";
            _unitOfWork.Appointments.Update(appointment);
            await _unitOfWork.QueueTickets.AddAsync(ticket);
            await _unitOfWork.CompleteAsync();
            await transaction.CommitAsync();

            return nextNumber;
        }

        // دالة مساعدة بتحول من Entity لـ DTO عشان منكررش الكود
        private static AppointmentDto MapToDto(Appointment a)
        {
            return new AppointmentDto
            {
                AppointmentId = a.AppointmentId,
                PatientName = a.Patient?.User?.FullName ?? "",
                DoctorName = a.Doctor?.User?.FullName ?? "",
                SpecializationName = a.Doctor?.Specialization?.Name ?? "",
                AppointmentDate = a.AppointmentDate,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                Status = a.Status,
                QueueNumber = a.QueueTicket?.QueueNumber
            };
        }
    }
}
