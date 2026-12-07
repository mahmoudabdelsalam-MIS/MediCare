using System.Security.Claims;
using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Controllers
{
    [Authorize(Roles = "Patient,Doctor,Admin")]
    public class TreatmentPlansController : Controller
    {
        private readonly ITreatmentPlanService _treatmentPlanService;
        private readonly IMedicalRecordService _medicalRecordService;
        private readonly IAppointmentService _appointmentService;
        private readonly IPatientService _patientService;

        public TreatmentPlansController(
            ITreatmentPlanService treatmentPlanService,
            IMedicalRecordService medicalRecordService,
            IAppointmentService appointmentService,
            IPatientService patientService)
        {
            _treatmentPlanService = treatmentPlanService;
            _medicalRecordService = medicalRecordService;
            _appointmentService = appointmentService;
            _patientService = patientService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? patientId)
        {
            int targetPatientId;
            if (User.IsInRole("Admin") || User.IsInRole("Doctor"))
            {
                var patients = (await _patientService.GetAllAsync()).ToList();
                targetPatientId = patientId ?? patients.FirstOrDefault()?.PatientId ?? 0;
            }
            else
            {
                if (!int.TryParse(User.FindFirstValue("PatientId"), out targetPatientId))
                    return Forbid();
            }

            var records = targetPatientId > 0
                ? (await _medicalRecordService.GetByPatientIdAsync(targetPatientId)).OrderByDescending(r => r.RecordedAt).ToList()
                : new List<MedicalRecordDto>();

            var allPlans = new List<TreatmentPlanDto>();
            foreach (var rec in records)
            {
                var plans = await _treatmentPlanService.GetByMedicalRecordIdAsync(rec.MedicalRecordId);
                allPlans.AddRange(plans);
            }

            var vm = new TreatmentPlansPageViewModel
            {
                Plans = allPlans.OrderByDescending(p => p.StartDate).ToList(),
                AvailableRecords = records
            };

            return View(vm);
        }

        [Authorize(Roles = "Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateTreatmentPlanDto dto)
        {
            if (!int.TryParse(User.FindFirstValue("DoctorId"), out int doctorId))
                return Forbid();

            dto.DoctorId = doctorId;
            var record = await _medicalRecordService.GetByIdAsync(dto.MedicalRecordId);
            if (record == null)
            {
                TempData["Error"] = "رقم الكشف غير صحيح.";
                return RedirectToAction(nameof(Index));
            }

            var myAppointments = await _appointmentService.GetByDoctorIdAsync(doctorId);
            if (!myAppointments.Any(a => a.AppointmentId == record.AppointmentId))
                return Forbid();

            if (dto.EndDate.HasValue && dto.EndDate.Value < dto.StartDate)
            {
                TempData["Error"] = "تاريخ نهاية الخطة لازم يكون بعد تاريخ البداية.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                await _treatmentPlanService.CreatePlanAsync(dto);
                TempData["Success"] = "تم إنشاء الخطة العلاجية بنجاح.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { patientId = record.PatientId });
        }

        [Authorize(Roles = "Admin,Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var plan = await _treatmentPlanService.GetByIdAsync(id);
            if (plan == null)
            {
                TempData["Error"] = "خطة العلاج غير موجودة.";
                return RedirectToAction(nameof(Index));
            }

            if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                if (!int.TryParse(User.FindFirstValue("DoctorId"), out int doctorId)) return Forbid();
                var record = await _medicalRecordService.GetByIdAsync(plan.MedicalRecordId);
                var myAppointments = await _appointmentService.GetByDoctorIdAsync(doctorId);
                if (record == null || !myAppointments.Any(a => a.AppointmentId == record.AppointmentId))
                    return Forbid();
            }

            var ok = await _treatmentPlanService.CompletePlanAsync(id);
            TempData[ok ? "Success" : "Error"] = ok ? "تم إنهاء الخطة العلاجية بنجاح." : "تعذر تحديث الخطة.";
            return RedirectToAction(nameof(Index));
        }
    }
}
