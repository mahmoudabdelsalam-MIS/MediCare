using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Controllers
{
    public class DoctorsController : Controller
    {
        private readonly IDoctorService _doctorService;
        private readonly ISpecializationService _specializationService;
        private readonly IWorkingHourService _workingHourService;
        private readonly IAppointmentService _appointmentService;

        public DoctorsController(
            IDoctorService doctorService,
            ISpecializationService specializationService,
            IWorkingHourService workingHourService,
            IAppointmentService appointmentService)
        {
            _doctorService = doctorService;
            _specializationService = specializationService;
            _workingHourService = workingHourService;
            _appointmentService = appointmentService;
        }

        private IActionResult? BlockNonPatientFromBookingPages()
        {
            if (User.IsInRole("Doctor"))
            {
                TempData["Error"] = "لا يمكن للطبيب حجز موعد لدى طبيب آخر من حساب الطبيب، يرجى تسجيل الدخول بحساب مريض أولاً.";
                return RedirectToAction("Workspace", "MedicalRecords");
            }
            if (User.IsInRole("Admin"))
            {
                TempData["Error"] = "لا يمكن لمدير النظام حجز موعد من حساب الإدارة، يرجى تسجيل الدخول بحساب مريض أولاً.";
                return RedirectToAction("Index", "Specializations");
            }
            if (User.IsInRole("Receptionist"))
            {
                TempData["Error"] = "صلاحيات موظف الاستقبال مخصصة لإدارة الطابور والـ QR وتنظيم المواعيد فقط.";
                return RedirectToAction("QueueDesk", "Appointments");
            }
            return null;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, int? specializationId, decimal? maxFee)
        {
            var blocked = BlockNonPatientFromBookingPages();
            if (blocked != null) return blocked;

            var doctors = specializationId.HasValue
                ? await _doctorService.GetBySpecializationAsync(specializationId.Value)
                : await _doctorService.GetAllAsync();

            doctors = doctors.Where(d => d.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var q = search.Trim();
                doctors = doctors.Where(d =>
                    d.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    d.SpecializationName.Contains(q, StringComparison.OrdinalIgnoreCase));
            }

            if (maxFee.HasValue && maxFee.Value > 0)
            {
                var clamped = Math.Min(maxFee.Value, 1000m);
                doctors = doctors.Where(d => d.ConsultationFee <= clamped);
                maxFee = clamped;
            }

            var vm = new DoctorsIndexViewModel
            {
                Doctors = doctors.ToList(),
                Specializations = (await _specializationService.GetAllAsync()).ToList(),
                Search = search,
                SelectedSpecializationId = specializationId,
                MaxFee = maxFee
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var blocked = BlockNonPatientFromBookingPages();
            if (blocked != null) return blocked;

            var doctor = await _doctorService.GetByIdAsync(id);
            if (doctor == null || !doctor.IsActive)
            {
                TempData["Error"] = "الطبيب غير موجود أو غير متاح حالياً.";
                return RedirectToAction(nameof(Index));
            }

            var workingHours = (await _workingHourService.GetByDoctorIdAsync(id)).ToList();
            var appointments = (await _appointmentService.GetByDoctorIdAsync(id))
                .Where(a => a.AppointmentDate >= DateOnly.FromDateTime(DateTime.Today) && a.Status != "Cancelled")
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.StartTime)
                .ToList();

            var suggestedDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
            if (workingHours.Any())
            {
                for (int i = 0; i < 14; i++)
                {
                    var candidate = DateOnly.FromDateTime(DateTime.Today.AddDays(i));
                    var dayName = candidate.DayOfWeek.ToString();
                    if (workingHours.Any(w => string.Equals(w.DayOfWeek, dayName, StringComparison.OrdinalIgnoreCase)))
                    {
                        if (i == 0 && DateTime.Now.TimeOfDay >= new TimeSpan(16, 0, 0)) continue;
                        suggestedDate = candidate;
                        break;
                    }
                }
            }

            var vm = new DoctorDetailsViewModel
            {
                Doctor = doctor,
                WorkingHours = workingHours,
                ExistingAppointments = appointments,
                SuggestedDate = suggestedDate
            };

            return View(vm);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateDoctorDto dto)
        {
            if (dto.ConsultationFee < 50 || dto.ConsultationFee > 1000)
            {
                TempData["Error"] = "سعر الكشف يجب أن يكون بين 50 و 1000 جنيه كحد أقصى.";
                return RedirectToAction("Index", "Specializations");
            }

            if (dto.YearsOfExperience < 0 || dto.YearsOfExperience > 60)
            {
                TempData["Error"] = "سنوات الخبرة يجب أن تكون بين 0 و 60 سنة.";
                return RedirectToAction("Index", "Specializations");
            }

            if (!ModelState.IsValid)
            {
                var firstErr = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                    ?? "يرجى التأكد من إدخال جميع بيانات الطبيب بشكل صحيح.";
                TempData["Error"] = firstErr;
                return RedirectToAction("Index", "Specializations");
            }

            try
            {
                var created = await _doctorService.CreateDoctorAsync(dto);
                TempData["Success"] = $"تمت إضافة الطبيب {created.FullName} بنجاح.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("Index", "Specializations");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var ok = await _doctorService.ToggleActiveStatusAsync(id);
            TempData[ok ? "Success" : "Error"] = ok ? "تم تعديل حالة الطبيب بنجاح." : "الطبيب غير موجود.";
            return RedirectToAction("Index", "Specializations");
        }
    }
}
