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
    public class AppointmentsController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public AppointmentsController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        /// <summary>
        /// عرض كل الحجوزات في العيادة (للأدمن فقط)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var appointments = await _appointmentService.GetAllAsync();
            return Ok(appointments);
        }

        /// <summary>
        /// عرض حجوزات دكتور معين (الأدمن يشوف أي دكتور، الدكتور يشوف حجوزاته بس)
        /// </summary>
        [Authorize(Roles = "Admin,Doctor")]
        [HttpGet("doctor/{doctorId:int}")]
        public async Task<IActionResult> GetByDoctor(int doctorId)
        {
            if (User.IsInRole("Doctor"))
            {
                var doctorIdClaim = User.FindFirstValue("DoctorId");
                if (!int.TryParse(doctorIdClaim, out int currentDoctorId) || currentDoctorId != doctorId)
                {
                    return Forbid();
                }
            }

            var appointments = await _appointmentService.GetByDoctorIdAsync(doctorId);
            return Ok(appointments);
        }

        /// <summary>
        /// عرض حجوزات مريض معين (الأدمن والدكتور يشوفوا أي مريض، المريض يشوف حجوزاته بس)
        /// </summary>
        [HttpGet("patient/{patientId:int}")]
        public async Task<IActionResult> GetByPatient(int patientId)
        {
            if (!CanAccessPatient(patientId))
            {
                return Forbid();
            }

            var appointments = await _appointmentService.GetByPatientIdAsync(patientId);
            return Ok(appointments);
        }

        /// <summary>
        /// حجز ميعاد جديد (المريض بيحجز لنفسه، الأدمن بيحجز لأي مريض من الاستقبال)
        /// </summary>
        [Authorize(Roles = "Admin,Patient")]
        [HttpPost]
        public async Task<IActionResult> Book([FromBody] CreateAppointmentDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // المريض يحجز لنفسه بس، حتى لو بعت PatientId تاني في الطلب
            if (User.IsInRole("Patient"))
            {
                var patientIdClaim = User.FindFirstValue("PatientId");
                if (!int.TryParse(patientIdClaim, out int currentPatientId))
                {
                    return Forbid();
                }

                dto.PatientId = currentPatientId;
            }

            try
            {
                var appointment = await _appointmentService.BookAppointmentAsync(dto);
                return Ok(appointment);
            }
            catch (Exception ex)
            {
                // أخطاء الحجز المعروفة (ميعاد متعارض، بيانات ناقصة) بتوصل برسالة عربية من الـ Service
                return ErrorResponse(ex);
            }
        }

        /// <summary>
        /// إلغاء حجز (المريض والدكتور يلغوا حجوزاتهم بس، الأدمن يلغي أي حجز)
        /// </summary>
        [HttpPut("{id:int}/cancel")]
        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            if (User.IsInRole("Patient"))
            {
                var patientIdClaim = User.FindFirstValue("PatientId");
                if (!int.TryParse(patientIdClaim, out int currentPatientId))
                {
                    return Forbid();
                }

                // نتأكد إن الحجز ده فعلاً بتاع المريض صاحب الجلسة
                var patientAppointments = await _appointmentService.GetByPatientIdAsync(currentPatientId);
                if (!patientAppointments.Any(a => a.AppointmentId == id))
                {
                    return Forbid();
                }
            }
            else if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                var doctorIdClaim = User.FindFirstValue("DoctorId");
                if (!int.TryParse(doctorIdClaim, out int currentDoctorId))
                {
                    return Forbid();
                }

                // الدكتور يلغي حجوزاته بس، مش حجوزات دكتور تاني
                var doctorAppointments = await _appointmentService.GetByDoctorIdAsync(currentDoctorId);
                if (!doctorAppointments.Any(a => a.AppointmentId == id))
                {
                    return Forbid();
                }
            }
            else if (!User.IsInRole("Admin"))
            {
                return Forbid();
            }

            try
            {
                var cancelled = await _appointmentService.CancelAppointmentAsync(id);
                if (!cancelled)
                {
                    return NotFound(new { message = "الحجز ده مش موجود." });
                }

                return Ok(new { message = "تم إلغاء الحجز بنجاح." });
            }
            catch (Exception ex)
            {
                return ErrorResponse(ex);
            }
        }

        /// <summary>
        /// تسجيل حضور المريض في الاستقبال (Check-In) وإصدار رقم تذكرة الطابور (للأدمن والدكتور)
        /// </summary>
        [Authorize(Roles = "Admin,Doctor")]
        [HttpPost("{id:int}/check-in")]
        public async Task<IActionResult> CheckIn(int id)
        {
            // الدكتور بيعمل Check-In لمرضاه بس، الأدمن بيعمل لأي حجز
            if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                var doctorIdClaim = User.FindFirstValue("DoctorId");
                if (!int.TryParse(doctorIdClaim, out int currentDoctorId))
                {
                    return Forbid();
                }

                var myAppointments = await _appointmentService.GetByDoctorIdAsync(currentDoctorId);
                if (!myAppointments.Any(a => a.AppointmentId == id))
                {
                    return Forbid();
                }
            }

            try
            {
                var queueNumber = await _appointmentService.CheckInAndGenerateTicketAsync(id);
                return Ok(new
                {
                    queueNumber,
                    message = $"تم تسجيل الحضور، رقم الدور هو {queueNumber}."
                });
            }
            catch (Exception ex)
            {
                return ErrorResponse(ex);
            }
        }

        #region Helper Methods

        // الـ Service بترمي Exception عادي برسالة عربية للأخطاء المعروفة، فبنعرضها زي ما هي.
        // أي خطأ تاني (زي خطأ الداتابيز) منعرضوش للعميل، بنرجع رسالة عامة بدله.
        private IActionResult ErrorResponse(Exception ex)
        {
            if (ex.GetType() == typeof(Exception))
            {
                return BadRequest(new { message = ex.Message });
            }

            return StatusCode(500, new { message = "حصل خطأ غير متوقع، حاول تاني." });
        }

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
