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
            // 1. نتأكد إن الدكتور معندوش حجز تاني متعارض في نفس اليوم ونفس الوقت
            var overlapping = await _unitOfWork.Appointments.FindAsync(a =>
                a.DoctorId == dto.DoctorId &&
                a.AppointmentDate == dto.AppointmentDate &&
                a.Status != "Cancelled" &&
                dto.StartTime < a.EndTime &&
                dto.EndTime > a.StartTime);

            if (overlapping.Any())
                throw new Exception("الميعاد ده محجوز بالفعل عند الدكتور، اختار وقت تاني.");

            // 2. نضيف الحجز الجديد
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
            var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
            if (appointment == null) return false;

            appointment.Status = "Cancelled";
            _unitOfWork.Appointments.Update(appointment);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<int> CheckInAndGenerateTicketAsync(int appointmentId)
        {
            // لما المريض يوصل العيادة بنعمله Check-In ونطلعله رقم دور في الطابور
            var appointment = await _unitOfWork.Appointments.FirstOrDefaultAsync(
                a => a.AppointmentId == appointmentId, a => a.QueueTicket!);

            if (appointment == null)
                throw new Exception("الحجز ده مش موجود.");

            if (appointment.QueueTicket != null)
                return appointment.QueueTicket.QueueNumber; // لو قطع تذكرة قبل كده نرجع نفس الرقم

            // نحسب آخر رقم دور اتاخد للدكتور ده في نفس اليوم ونزود عليه 1
            var todayTickets = await _unitOfWork.QueueTickets.FindAsync(t =>
                t.Appointment.DoctorId == appointment.DoctorId &&
                t.Appointment.AppointmentDate == appointment.AppointmentDate);

            int nextNumber = todayTickets.Any() ? todayTickets.Max(t => t.QueueNumber) + 1 : 1;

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