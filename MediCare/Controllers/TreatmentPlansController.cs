using System.Security.Claims;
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
    public class TreatmentPlansController : ControllerBase
    {
        private readonly ITreatmentPlanService _treatmentPlanService;
        private readonly IMedicalRecordService _medicalRecordService;

        public TreatmentPlansController(
            ITreatmentPlanService treatmentPlanService,
            IMedicalRecordService medicalRecordService)
        {
            _treatmentPlanService = treatmentPlanService;
            _medicalRecordService = medicalRecordService;
        }

        /// <summary>
        /// خطط العلاج الخاصة بكشف معين (الأدمن والدكتور يشوفوا أى كشف، المريض يشوف كشوفاته بس)
        /// </summary>
        [HttpGet("record/{medicalRecordId:int}")]
        public async Task<IActionResult> GetByRecord(int medicalRecordId)
        {
            if (!await CanAccessRecordAsync(medicalRecordId))
            {
                return Forbid();
            }

            var plans = await _treatmentPlanService.GetByMedicalRecordIdAsync(medicalRecordId);
            return Ok(plans);
        }

        /// <summary>
        /// الدكتور بيكتب خطة علاج جديدة (الـ DoctorId بيتاخد من الكوكى)
        /// </summary>
        [Authorize(Roles = "Doctor")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTreatmentPlanDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (!TryGetClaimId("DoctorId", out int doctorId))
            {
                return Forbid();
            }

            dto.DoctorId = doctorId;

            if (dto.EndDate.HasValue && dto.EndDate.Value < dto.StartDate)
            {
                return BadRequest(new { message = "تاريخ نهاية الخطة لازم يكون بعد تاريخ البداية." });
            }

            try
            {
                var created = await _treatmentPlanService.CreatePlanAsync(dto);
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
                    new { message = "حدث خطأ غير متوقع أثناء حفظ خطة العلاج." });
            }
        }

        /// <summary>
        /// تحديد إن خطة العلاج خلصت (للدكتور والأدمن)
        /// </summary>
        [Authorize(Roles = "Admin,Doctor")]
        [HttpPut("{id:int}/complete")]
        [HttpPost("{id:int}/complete")]
        public async Task<IActionResult> Complete(int id)
        {
            var done = await _treatmentPlanService.CompletePlanAsync(id);
            if (!done)
            {
                return NotFound(new { message = "خطة العلاج دى مش موجودة." });
            }

            return Ok(new { message = "تم إنهاء خطة العلاج بنجاح." });
        }

        #region Helper Methods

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

        private bool TryGetClaimId(string claimType, out int id)
        {
            return int.TryParse(User.FindFirstValue(claimType), out id);
        }

        #endregion
    }
}
