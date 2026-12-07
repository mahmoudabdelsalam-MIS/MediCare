using System.Security.Claims;
using System.Text.Json;
using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Controllers
{
    [Authorize(Roles = "Patient,Doctor,Admin")]
    public class PrescriptionsController : Controller
    {
        private readonly IPrescriptionService _prescriptionService;
        private readonly IMedicalRecordService _medicalRecordService;
        private readonly IAppointmentService _appointmentService;
        private readonly IPatientService _patientService;

        public PrescriptionsController(
            IPrescriptionService prescriptionService,
            IMedicalRecordService medicalRecordService,
            IAppointmentService appointmentService,
            IPatientService patientService)
        {
            _prescriptionService = prescriptionService;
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

            var patient = targetPatientId > 0 ? await _patientService.GetByIdAsync(targetPatientId) : null;
            var prescriptions = targetPatientId > 0
                ? (await _prescriptionService.GetByPatientIdAsync(targetPatientId))
                    .OrderByDescending(p => p.PrescriptionDate)
                    .ToList()
                : new List<PrescriptionDto>();

            var vm = new PrescriptionsPageViewModel
            {
                Prescriptions = prescriptions,
                PatientName = patient?.FullName ?? User.Identity?.Name ?? "المريض"
            };

            return View(vm);
        }

        [Authorize(Roles = "Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreatePrescriptionDto dto)
        {
            if (!int.TryParse(User.FindFirstValue("DoctorId"), out int doctorId))
                return Forbid();

            dto.DoctorId = doctorId;
            var record = await _medicalRecordService.GetByIdAsync(dto.MedicalRecordId);
            if (record == null)
            {
                TempData["Error"] = "رقم الكشف (MedicalRecordId) غير صحيح.";
                return RedirectToAction("Workspace", "MedicalRecords");
            }

            var myAppointments = await _appointmentService.GetByDoctorIdAsync(doctorId);
            if (!myAppointments.Any(a => a.AppointmentId == record.AppointmentId))
                return Forbid();

            try
            {
                using var _ = JsonDocument.Parse(dto.MedicationsJson);
                await _prescriptionService.CreatePrescriptionAsync(dto);
                TempData["Success"] = "تم إصدار الروشتة الطبية وحفظها بنجاح.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("Index", "MedicalRecords", new { patientId = record.PatientId });
        }
    }
}
