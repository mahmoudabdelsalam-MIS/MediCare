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
    public class PatientsController : ControllerBase
    {
        private readonly IPatientService _patientService;
        private readonly IAppointmentService _appointmentService;

        public PatientsController(IPatientService patientService, IAppointmentService appointmentService)
        {
            _patientService = patientService;
            _appointmentService = appointmentService;
        }

        /// <summary>
        /// عرض كل المرضى المسجلين (للأدمن والدكاترة فقط)
        /// </summary>
        [Authorize(Roles = "Admin,Doctor")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var patients = await _patientService.GetAllAsync();
            return Ok(patients);
        }

        /// <summary>
        /// عرض بيانات مريض واحد (الأدمن والدكتور يشوفوا أي مريض، المريض يشوف نفسه بس)
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            if (!CanAccessPatient(id))
            {
                return Forbid();
            }

            var patient = await _patientService.GetByIdAsync(id);
            if (patient == null)
            {
                return NotFound(new { message = "المريض ده مش موجود." });
            }

            return Ok(patient);
        }

        /// <summary>
        /// ملف المريض كامل: بياناته + كل حجوزاته (الأدمن والدكتور يشوفوا أي ملف، المريض يشوف ملفه بس)
        /// </summary>
        [HttpGet("{id:int}/file")]
        public async Task<IActionResult> GetFile(int id)
        {
            if (!CanAccessPatient(id))
            {
                return Forbid();
            }

            var patient = await _patientService.GetByIdAsync(id);
            if (patient == null)
            {
                return NotFound(new { message = "المريض ده مش موجود." });
            }

            var appointments = await _appointmentService.GetByPatientIdAsync(id);

            return Ok(new
            {
                patient,
                appointments
            });
        }

        #region Helper Methods

        // الأدمن والدكتور ليهم صلاحية على أي مريض، المريض ليه صلاحية على نفسه بس
        private bool CanAccessPatient(int patientId)
        {
            if (User.IsInRole("Admin") || User.IsInRole("Doctor"))
            {
                return true;
            }

            var patientIdClaim = User.FindFirstValue("PatientId");
            return int.TryParse(patientIdClaim, out int currentPatientId) && currentPatientId == patientId;
        }

        #endregion
    }
}
