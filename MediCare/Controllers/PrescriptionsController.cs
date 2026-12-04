using System.Security.Claims;
using System.Text.Json;
using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PrescriptionsController : ControllerBase
    {
        private readonly IPrescriptionService _prescriptionService;
        private readonly IMedicalRecordService _medicalRecordService;
        private readonly IAppointmentService _appointmentService;

        public PrescriptionsController(
            IPrescriptionService prescriptionService,
            IMedicalRecordService medicalRecordService,
            IAppointmentService appointmentService)
        {
            _prescriptionService = prescriptionService;
            _medicalRecordService = medicalRecordService;
            _appointmentService = appointmentService;
        }

        /// <summary>
        /// روشتات كشف معين (الأدمن والدكتور يشوفوا أى كشف، المريض يشوف كشوفاته بس)
        /// </summary>
        [HttpGet("record/{medicalRecordId:int}")]
        public async Task<IActionResult> GetByRecord(int medicalRecordId)
        {
            if (!await CanAccessRecordAsync(medicalRecordId))
            {
                return Forbid();
            }

            var prescriptions = await _prescriptionService.GetByMedicalRecordIdAsync(medicalRecordId);
            return Ok(prescriptions);
        }

        /// <summary>
        /// كل روشتات مريض معين (الأدمن والدكتور يشوفوا أى مريض، المريض يشوف روشتاته بس)
        /// </summary>
        [HttpGet("patient/{patientId:int}")]
        public async Task<IActionResult> GetByPatient(int patientId)
        {
            if (!CanAccessPatient(patientId))
            {
                return Forbid();
            }

            var prescriptions = await _prescriptionService.GetByPatientIdAsync(patientId);
            return Ok(prescriptions.OrderByDescending(p => p.PrescriptionDate));
        }

        /// <summary>
        /// الدكتور بيكتب روشتة جديدة (الـ DoctorId بيتاخد من الكوكى مش من الطلب)
        /// </summary>
        [Authorize(Roles = "Doctor")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreatePrescriptionDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (!TryGetClaimId("DoctorId", out int doctorId))
            {
                return Forbid();
            }

            // الدكتور اللى فى الجلسة هو اللى كاتب الروشتة حتى لو بعت DoctorId تانى
            dto.DoctorId = doctorId;

            // الكشف لازم يكون موجود
            var record = await _medicalRecordService.GetByIdAsync(dto.MedicalRecordId);
            if (record == null)
            {
                return BadRequest(new { message = "رقم الكشف (MedicalRecordId) غير صحيح." });
            }

            // والدكتور يكتب روشتة على كشوفه هو بس
            var myAppointments = await _appointmentService.GetByDoctorIdAsync(doctorId);
            if (!myAppointments.Any(a => a.AppointmentId == record.AppointmentId))
            {
                return StatusCode(StatusCodes.Status403Forbidden,
                    new { message = "مينفعش تكتب روشتة على كشف مش بتاعك." });
            }

            if (!IsValidJson(dto.MedicationsJson))
            {
                return BadRequest(new { message = "قائمة الأدوية (MedicationsJson) لازم تكون JSON صالح." });
            }

            try
            {
                var created = await _prescriptionService.CreatePrescriptionAsync(dto);
                return CreatedAtAction(nameof(GetByRecord),
                    new { medicalRecordId = created.MedicalRecordId }, created);
            }
            catch (DbUpdateException)
            {
                // غالباً MedicalRecordId مش موجود
                return BadRequest(new { message = "رقم الكشف (MedicalRecordId) غير صحيح." });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { message = "حدث خطأ غير متوقع أثناء حفظ الروشتة." });
            }
        }

        #region Helper Methods

        private static bool IsValidJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;

            try
            {
                using var _ = JsonDocument.Parse(json);
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        // المريض يقدر يشوف الكشف ده بس لو من كشوفاته هو
        private async Task<bool> CanAccessRecordAsync(int medicalRecordId)
        {
            if (User.IsInRole("Admin") || User.IsInRole("Doctor"))
            {
                return true;
            }

            if (!TryGetClaimId("PatientId", out int currentPatientId))
            {
                return false;
            }

            var myRecords = await _medicalRecordService.GetByPatientIdAsync(currentPatientId);
            return myRecords.Any(r => r.MedicalRecordId == medicalRecordId);
        }

        private bool CanAccessPatient(int patientId)
        {
            if (User.IsInRole("Admin") || User.IsInRole("Doctor"))
            {
                return true;
            }

            return TryGetClaimId("PatientId", out int currentPatientId) && currentPatientId == patientId;
        }

        private bool TryGetClaimId(string claimType, out int id)
        {
            return int.TryParse(User.FindFirstValue(claimType), out id);
        }

        #endregion
    }
}
