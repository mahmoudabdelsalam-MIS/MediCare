using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DoctorsController : ControllerBase
    {
        private readonly IDoctorService _service;

        public DoctorsController(IDoctorService service)
        {
            _service = service;
        }

        /// <summary>عرض كل الدكاترة (للمستخدمين المسجلين)</summary>
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var doctors = await _service.GetAllAsync();

            // الأدمن بس اللي يشوف الدكاترة الموقوفين، الباقي بيشوف الشغالين بس
            if (!User.IsInRole("Admin"))
            {
                doctors = doctors.Where(d => d.IsActive);
            }

            return Ok(doctors);
        }

        [Authorize]
        [HttpGet("by-specialization/{specializationId:int}")]
        public async Task<IActionResult> GetBySpecialization(int specializationId)
        {
            return Ok(await _service.GetBySpecializationAsync(specializationId));
        }

        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var doctor = await _service.GetByIdAsync(id);
            if (doctor == null) return NotFound(new { message = "الدكتور غير موجود." });
            return Ok(doctor);
        }

        /// <summary>إضافة دكتور جديد (Admin فقط)</summary>
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateDoctorDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var created = await _service.CreateDoctorAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = created.DoctorId }, created);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>تفعيل أو إيقاف دكتور (Admin فقط)</summary>
        [Authorize(Roles = "Admin")]
        [HttpPatch("{id:int}/toggle-status")]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var ok = await _service.ToggleActiveStatusAsync(id);
            if (!ok) return NotFound(new { message = "الدكتور غير موجود." });
            return Ok(new { message = "تم تعديل حالة الدكتور بنجاح." });
        }
    }
}
