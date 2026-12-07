using System.Security.Claims;
using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Data;
using MediCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Controllers
{
    public class AppointmentsController : Controller
    {
        private readonly IAppointmentService _appointmentService;
        private readonly ApplicationDbContext _db;

        public AppointmentsController(IAppointmentService appointmentService, ApplicationDbContext db)
        {
            _appointmentService = appointmentService;
            _db = db;
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Index(string? status)
        {
            IEnumerable<AppointmentDto> appointments;
            var role = User.FindFirstValue(ClaimTypes.Role) ?? "Patient";

            if (User.IsInRole("Admin") || User.IsInRole("Receptionist"))
            {
                appointments = await _appointmentService.GetAllAsync();
            }
            else if (User.IsInRole("Doctor"))
            {
                var docId = int.TryParse(User.FindFirstValue("DoctorId"), out var dId) ? dId : 0;
                appointments = docId > 0 ? await _appointmentService.GetByDoctorIdAsync(docId) : Enumerable.Empty<AppointmentDto>();
            }
            else
            {
                var patId = int.TryParse(User.FindFirstValue("PatientId"), out var pId) ? pId : 0;
                appointments = patId > 0 ? await _appointmentService.GetByPatientIdAsync(patId) : Enumerable.Empty<AppointmentDto>();
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                appointments = appointments.Where(a => string.Equals(a.Status, status, StringComparison.OrdinalIgnoreCase));
            }

            var vm = new AppointmentsIndexViewModel
            {
                Appointments = appointments.OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.StartTime).ToList(),
                SelectedStatus = status ?? "All",
                CurrentRole = role
            };

            return View(vm);
        }

        // المريض فقط يحجز موعد — الدكتور والأدمن وموظف الاستقبال لا يحجزون لأنفسهم
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(CreateAppointmentDto dto)
        {
            if (!User.IsInRole("Patient"))
            {
                TempData["Error"] = "حجز المواعيد متاح لحسابات المرضى فقط، يرجى تسجيل الدخول بحساب مريض أولاً.";
                return RedirectToAction("Index", "Home");
            }

            var patientIdClaim = User.FindFirstValue("PatientId");
            if (!int.TryParse(patientIdClaim, out int currentPatientId))
                return Forbid();

            dto.PatientId = currentPatientId;

            try
            {
                var created = await _appointmentService.BookAppointmentAsync(dto);
                TempData["Success"] = $"تم تأكيد حجز الموعد رقم #{created.AppointmentId} مع {created.DoctorName} يوم {created.AppointmentDate:yyyy-MM-dd} الساعة {created.StartTime:hh:mm tt}.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Details", "Doctors", new { id = dto.DoctorId });
            }
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            if (User.IsInRole("Patient"))
            {
                var patientIdClaim = User.FindFirstValue("PatientId");
                if (!int.TryParse(patientIdClaim, out int currentPatientId)) return Forbid();
                var mine = await _appointmentService.GetByPatientIdAsync(currentPatientId);
                if (!mine.Any(a => a.AppointmentId == id)) return Forbid();
            }
            else if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                var doctorIdClaim = User.FindFirstValue("DoctorId");
                if (!int.TryParse(doctorIdClaim, out int currentDoctorId)) return Forbid();
                var mine = await _appointmentService.GetByDoctorIdAsync(currentDoctorId);
                if (!mine.Any(a => a.AppointmentId == id)) return Forbid();
            }
            else if (!User.IsInRole("Admin") && !User.IsInRole("Receptionist"))
            {
                return Forbid();
            }

            try
            {
                var ok = await _appointmentService.CancelAppointmentAsync(id);
                TempData[ok ? "Success" : "Error"] = ok ? "تم إلغاء الحجز بنجاح." : "الحجز غير موجود.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // موظف الاستقبال والأدمن والطبيب يقدروا يعملوا Check-In وإصدار تذكرة QR
        [Authorize(Roles = "Receptionist,Admin,Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn(int id, string? returnAction = null)
        {
            if (User.IsInRole("Doctor") && !User.IsInRole("Admin") && !User.IsInRole("Receptionist"))
            {
                var doctorIdClaim = User.FindFirstValue("DoctorId");
                if (!int.TryParse(doctorIdClaim, out int currentDoctorId)) return Forbid();
                var mine = await _appointmentService.GetByDoctorIdAsync(currentDoctorId);
                if (!mine.Any(a => a.AppointmentId == id)) return Forbid();
            }

            try
            {
                var queueNumber = await _appointmentService.CheckInAndGenerateTicketAsync(id);
                TempData["Success"] = $"تم تسجيل الحضور بنجاح! رقم تذكرة الطابور هو Q-{queueNumber:D3}.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            if (string.Equals(returnAction, "QueueDesk", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction(nameof(QueueDesk));

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Queue()
        {
            var vm = await BuildQueueViewModelAsync();
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> TvDisplay()
        {
            var vm = await BuildQueueViewModelAsync();
            return View(vm);
        }

        [Authorize(Roles = "Receptionist,Admin,Doctor")]
        [HttpGet]
        public async Task<IActionResult> QueueDesk()
        {
            var vm = await BuildQueueViewModelAsync();
            var today = DateOnly.FromDateTime(DateTime.Today);
            var allToday = (User.IsInRole("Admin") || User.IsInRole("Receptionist"))
                ? await _appointmentService.GetAllAsync()
                : await _appointmentService.GetByDoctorIdAsync(int.Parse(User.FindFirstValue("DoctorId")!));

            vm.TodayPendingCheckIn = allToday
                .Where(a => a.AppointmentDate == today && a.Status == "Scheduled")
                .OrderBy(a => a.StartTime)
                .ToList();

            return View(vm);
        }

        [Authorize(Roles = "Receptionist,Admin,Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQueueStatus(int ticketId, string status)
        {
            var ticket = await _db.QueueTickets.FirstOrDefaultAsync(t => t.TicketId == ticketId);
            if (ticket == null)
            {
                TempData["Error"] = "التذكرة غير موجودة.";
                return RedirectToAction(nameof(QueueDesk));
            }

            ticket.Status = status;
            if (status == "Completed") ticket.CompletedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"تم تحديث حالة التذكرة Q-{ticket.QueueNumber:D3} إلى {ArabicHelper.TranslateQueueStatus(status)}.";
            return RedirectToAction(nameof(QueueDesk));
        }

        [Authorize(Roles = "Receptionist,Admin,Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CallNext()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var tickets = await _db.QueueTickets
                .Include(t => t.Appointment)
                .Where(t => t.Appointment.AppointmentDate == today && t.Status != "Completed" && t.Status != "Cancelled")
                .OrderBy(t => t.QueueNumber)
                .ToListAsync();

            var currentCalled = tickets.FirstOrDefault(t => t.Status == "Called");
            if (currentCalled != null) currentCalled.Status = "Serving";

            var nextWaiting = tickets.FirstOrDefault(t => t.Status == "Waiting");
            if (nextWaiting != null)
            {
                nextWaiting.Status = "Called";
                await _db.SaveChangesAsync();
                TempData["Success"] = $"تم نداء التذكرة التالية Q-{nextWaiting.QueueNumber:D3}.";
            }
            else
            {
                await _db.SaveChangesAsync();
                TempData["Error"] = "لا توجد تذاكر أخرى في حالة الانتظار اليوم.";
            }

            return RedirectToAction(nameof(QueueDesk));
        }

        private async Task<QueuePageViewModel> BuildQueueViewModelAsync()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var currentPatientId = int.TryParse(User.FindFirstValue("PatientId"), out var pid) ? pid : (int?)null;

            var tickets = await _db.QueueTickets
                .AsNoTracking()
                .Include(t => t.Appointment).ThenInclude(a => a.Doctor).ThenInclude(d => d.User)
                .Include(t => t.Appointment).ThenInclude(a => a.Doctor).ThenInclude(d => d.Specialization)
                .Where(t => t.Appointment.AppointmentDate == today && t.Status != "Cancelled")
                .OrderBy(t => t.QueueNumber)
                .ToListAsync();

            int waitingIndex = 0;
            var items = tickets.Select(t =>
            {
                int est = 0;
                if (t.Status == "Waiting")
                {
                    waitingIndex++;
                    est = waitingIndex * 12;
                }
                else if (t.Status == "Called")
                {
                    est = 2;
                }

                return new QueueItemViewModel
                {
                    TicketId = t.TicketId,
                    AppointmentId = t.AppointmentId,
                    QueueNumber = t.QueueNumber,
                    DoctorName = t.Appointment.Doctor?.User?.FullName ?? "الطبيب",
                    SpecializationName = t.Appointment.Doctor?.Specialization?.Name ?? "",
                    Status = t.Status,
                    CheckInTime = t.CheckInTime,
                    IsCurrentUser = currentPatientId.HasValue && t.Appointment.PatientId == currentPatientId.Value,
                    EstimatedWaitMinutes = est
                };
            }).ToList();

            return new QueuePageViewModel
            {
                TodayTickets = items,
                MyTicket = items.FirstOrDefault(i => i.IsCurrentUser) ?? items.FirstOrDefault(i => i.Status == "Waiting" || i.Status == "Called" || i.Status == "Serving")
            };
        }
    }
}
