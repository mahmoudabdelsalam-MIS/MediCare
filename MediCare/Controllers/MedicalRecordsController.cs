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
    [Authorize(Roles = "Patient,Doctor,Admin")]
    public class MedicalRecordsController : Controller
    {
        private readonly IMedicalRecordService _medicalRecordService;
        private readonly IAppointmentService _appointmentService;
        private readonly IPrescriptionService _prescriptionService;
        private readonly ITreatmentPlanService _treatmentPlanService;
        private readonly IPatientService _patientService;
        private readonly IDoctorService _doctorService;
        private readonly ApplicationDbContext _db;

        public MedicalRecordsController(
            IMedicalRecordService medicalRecordService,
            IAppointmentService appointmentService,
            IPrescriptionService prescriptionService,
            ITreatmentPlanService treatmentPlanService,
            IPatientService patientService,
            IDoctorService doctorService,
            ApplicationDbContext db)
        {
            _medicalRecordService = medicalRecordService;
            _appointmentService = appointmentService;
            _prescriptionService = prescriptionService;
            _treatmentPlanService = treatmentPlanService;
            _patientService = patientService;
            _doctorService = doctorService;
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? patientId)
        {
            var vm = new MedicalRecordsPageViewModel();

            if (User.IsInRole("Admin") || User.IsInRole("Doctor"))
            {
                vm.Patients = (await _patientService.GetAllAsync()).ToList();
                vm.SelectedPatientId = patientId ?? vm.Patients.FirstOrDefault()?.PatientId;
            }
            else
            {
                if (!int.TryParse(User.FindFirstValue("PatientId"), out int currentPatientId))
                    return Forbid();
                vm.SelectedPatientId = currentPatientId;
            }

            if (vm.SelectedPatientId.HasValue)
            {
                vm.Records = (await _medicalRecordService.GetByPatientIdAsync(vm.SelectedPatientId.Value))
                    .OrderByDescending(r => r.RecordedAt)
                    .ToList();

                foreach (var rec in vm.Records)
                {
                    vm.PrescriptionsByRecord[rec.MedicalRecordId] =
                        (await _prescriptionService.GetByMedicalRecordIdAsync(rec.MedicalRecordId)).ToList();
                    vm.PlansByRecord[rec.MedicalRecordId] =
                        (await _treatmentPlanService.GetByMedicalRecordIdAsync(rec.MedicalRecordId)).ToList();
                }
            }

            return View(vm);
        }

        [Authorize(Roles = "Doctor")]
        [HttpGet]
        public async Task<IActionResult> Workspace(int? appointmentId)
        {
            if (!int.TryParse(User.FindFirstValue("DoctorId"), out int doctorId))
                return Forbid();

            var doctor = await _doctorService.GetByIdAsync(doctorId);
            var appointments = (await _appointmentService.GetByDoctorIdAsync(doctorId))
                .OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.StartTime)
                .ToList();

            var selectedApt = appointmentId.HasValue
                ? appointments.FirstOrDefault(a => a.AppointmentId == appointmentId.Value)
                : appointments.FirstOrDefault(a => a.Status != "Cancelled" && a.Status != "Completed") ?? appointments.FirstOrDefault();

            int? selectedPatientId = null;
            if (selectedApt != null)
            {
                var aptEntity = await _db.Appointments.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.AppointmentId == selectedApt.AppointmentId);
                selectedPatientId = aptEntity?.PatientId;
            }

            var recentRecords = selectedPatientId.HasValue
                ? (await _medicalRecordService.GetByPatientIdAsync(selectedPatientId.Value))
                    .OrderByDescending(r => r.RecordedAt).Take(5).ToList()
                : new List<MedicalRecordDto>();

            var vm = new DoctorWorkspaceViewModel
            {
                Doctor = doctor,
                Appointments = appointments,
                SelectedAppointment = selectedApt,
                SelectedPatientId = selectedPatientId,
                RecentRecords = recentRecords
            };

            return View(vm);
        }

        [Authorize(Roles = "Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CreateMedicalRecordDto dto,
            string? medicationsJson,
            string? prescriptionNotes,
            string? planDescription,
            DateOnly? planStartDate,
            DateOnly? planEndDate)
        {
            if (!int.TryParse(User.FindFirstValue("DoctorId"), out int doctorId))
                return Forbid();

            var doctorAppointments = await _appointmentService.GetByDoctorIdAsync(doctorId);
            var appointment = doctorAppointments.FirstOrDefault(a => a.AppointmentId == dto.AppointmentId);
            if (appointment == null)
            {
                TempData["Error"] = "الحجز ده مش بتاعك أو مش موجود.";
                return RedirectToAction(nameof(Workspace));
            }

            if (string.Equals(appointment.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "مينفعش تسجل كشف على حجز ملغي.";
                return RedirectToAction(nameof(Workspace), new { appointmentId = dto.AppointmentId });
            }

            var existing = await _medicalRecordService.GetByAppointmentIdAsync(dto.AppointmentId);
            if (existing != null)
            {
                TempData["Error"] = "الكشف الخاص بالحجز ده متسجل قبل كده.";
                return RedirectToAction(nameof(Workspace), new { appointmentId = dto.AppointmentId });
            }

            // Ensure real PatientId from DB appointment
            var aptEntity = await _db.Appointments.AsNoTracking()
                .FirstOrDefaultAsync(a => a.AppointmentId == dto.AppointmentId);
            if (aptEntity == null)
            {
                TempData["Error"] = "الحجز غير موجود.";
                return RedirectToAction(nameof(Workspace));
            }
            dto.PatientId = aptEntity.PatientId;

            try
            {
                var createdRecord = await _medicalRecordService.CreateRecordAsync(dto);

                // Optional Prescription in same visit save
                if (!string.IsNullOrWhiteSpace(medicationsJson) && medicationsJson.Trim() != "[]")
                {
                    await _prescriptionService.CreatePrescriptionAsync(new CreatePrescriptionDto
                    {
                        MedicalRecordId = createdRecord.MedicalRecordId,
                        DoctorId = doctorId,
                        MedicationsJson = medicationsJson,
                        Notes = prescriptionNotes
                    });
                }

                // Optional Treatment Plan in same visit save
                if (!string.IsNullOrWhiteSpace(planDescription))
                {
                    var start = planStartDate ?? DateOnly.FromDateTime(DateTime.Today);
                    await _treatmentPlanService.CreatePlanAsync(new CreateTreatmentPlanDto
                    {
                        MedicalRecordId = createdRecord.MedicalRecordId,
                        DoctorId = doctorId,
                        PlanDescription = planDescription.Trim(),
                        StartDate = start,
                        EndDate = planEndDate
                    });
                }

                TempData["Success"] = $"تم حفظ السجل الطبي رقم #{createdRecord.MedicalRecordId} والروشتة والخطة العلاجية بنجاح في قاعدة البيانات!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Workspace), new { appointmentId = dto.AppointmentId });
        }
    }
}
