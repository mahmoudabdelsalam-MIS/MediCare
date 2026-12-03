using System.Security.Claims;
using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class MedicalRecordsController : ControllerBase
    {
        private readonly IMedicalRecordService _medicalRecordService;
        private readonly IAppointmentService _appointmentService;

        public MedicalRecordsController(
            IMedicalRecordService medicalRecordService,
            IAppointmentService appointmentService)
        {
            _medicalRecordService = medicalRecordService;
            _appointmentService = appointmentService;
        }

        /// <summary>
        /// التاريخ المرضى للمريض (الأدمن والدكتور يشوفوا أى مريض، المريض يشوف تاريخه بس)
        /// </summary>
        [HttpGet("patient/{patientId:int}")]
        public async Task<IActionResult> GetByPatient(int patientId)
        {
            if (!CanAccessPatient(patientId))
            {
                return Forbid();
            }

            var records = await _medicalRecordService.GetByPatientIdAsync(patientId);
            return Ok(records.OrderByDescending(r => r.RecordedAt));
        }

        /// <summary>
        /// الكشف الطبى الخاص بحجز معين
        /// </summary>
        [HttpGet("appointment/{appointmentId:int}")]
        public async Task<IActionResult> GetByAppointment(int appointmentId)
        {
            var record = await _medicalRecordService.GetByAppointmentIdAsync(appointmentId);
            if (record == null)
            {
                return NotFound(new { message = "مفيش كشف مسجل للحجز ده." });
            }

            if (!CanAccessPatient(record.PatientId))
            {
                return Forbid();
            }

            return Ok(record);
        }

        /// <summary>
        /// الدكتور بيسجل التشخيص والكشف على حجز بتاعه (بيغير حالة الحجز لـ Completed)
        /// </summary>
        [Authorize(Roles = "Doctor")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateMedicalRecordDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (!TryGetClaimId("DoctorId", out int doctorId))
            {
                return Forbid();
            }

            // 1. الحجز لازم يكون بتاع الدكتور صاحب الجلسة
            var doctorAppointments = await _appointmentService.GetByDoctorIdAsync(doctorId);
            var appointment = doctorAppointments.FirstOrDefault(a => a.AppointmentId == dto.AppointmentId);
            if (appointment == null)
            {
                return StatusCode(StatusCodes.Status403Forbidden,
                    new { message = "الحجز ده مش بتاعك أو مش موجود." });
            }

            if (string.Equals(appointment.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = "مينفعش تسجل كشف على حجز ملغى." });
            }

            // 2. الحجز لازم يكون فعلاً بتاع المريض اللى اتبعت فى الطلب
            var patientAppointments = await _appointmentService.GetByPatientIdAsync(dto.PatientId);
            if (!patientAppointments.Any(a => a.AppointmentId == dto.AppointmentId))
            {
                return BadRequest(new { message = "الحجز ده مش تابع للمريض المحدد." });
            }

            // 3. كل حجز ليه كشف واحد بس
            var existing = await _medicalRecordService.GetByAppointmentIdAsync(dto.AppointmentId);
            if (existing != null)
            {
                return Conflict(new { message = "الكشف الخاص بالحجز ده متسجل قبل كده." });
            }

            // 4. لو ده كشف متابعة، الكشف الأصلى لازم يكون لنفس المريض
            if (dto.ParentRecordId.HasValue)
            {
                var patientRecords = await _medicalRecordService.GetByPatientIdAsync(dto.PatientId);
                if (!patientRecords.Any(r => r.MedicalRecordId == dto.ParentRecordId.Value))
                {
                    return BadRequest(new { message = "الكشف الأصلى (ParentRecordId) مش تابع للمريض ده." });
                }
            }

            try
            {
                var created = await _medicalRecordService.CreateRecordAsync(dto);
                return CreatedAtAction(nameof(GetByAppointment),
                    new { appointmentId = created.AppointmentId }, created);
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { message = "حدث خطأ غير متوقع أثناء حفظ الكشف." });
            }
        }

        #region Helper Methods

        // الأدمن والدكتور ليهم صلاحية على أى مريض، المريض ليه صلاحية على نفسه بس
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
