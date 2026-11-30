using System.Security.Claims;
using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WorkingHoursController : ControllerBase
    {
        private readonly IWorkingHourService _service;

        public WorkingHoursController(IWorkingHourService service)
        {
            _service = service;
        }

        /// <summary>مواعيد عمل دكتور معين (للمستخدمين المسجلين)</summary>
        [Authorize]
        [HttpGet("doctor/{doctorId:int}")]
        public async Task<IActionResult> GetByDoctor(int doctorId)
        {
            return Ok(await _service.GetByDoctorIdAsync(doctorId));
        }

        /// <summary>إضافة ميعاد عمل (Admin، أو الدكتور لنفسه فقط)</summary>
        [Authorize(Roles = "Admin,Doctor")]
        [HttpPost]
        public async Task<IActionResult> Add([FromBody] CreateWorkingHourDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (User.IsInRole("Doctor") && !IsOwnDoctorId(dto.DoctorId))
                return Forbid();

            try
            {
                var created = await _service.AddWorkingHourAsync(dto);
                return Ok(created);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Roles = "Admin,Doctor")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            // الدكتور بيحذف بس مواعيده هو
            if (User.IsInRole("Doctor"))
            {
                var claim = User.FindFirstValue("DoctorId");
                if (!int.TryParse(claim, out var myDoctorId)) return Forbid();
                var mine = await _service.GetByDoctorIdAsync(myDoctorId);
                if (!mine.Any(w => w.WorkingHourId == id)) return Forbid();
            }

            var ok = await _service.DeleteWorkingHourAsync(id);
            if (!ok) return NotFound(new { message = "الميعاد غير موجود." });
            return Ok(new { message = "تم حذف الميعاد بنجاح." });
        }

        private bool IsOwnDoctorId(int doctorId)
        {
            var claim = User.FindFirstValue("DoctorId");
            return int.TryParse(claim, out var id) && id == doctorId;
        }
    }
}
