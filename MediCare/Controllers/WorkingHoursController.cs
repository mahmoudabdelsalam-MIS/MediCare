using System.Security.Claims;
using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Controllers
{
    [Authorize(Roles = "Admin,Doctor")]
    public class WorkingHoursController : Controller
    {
        private readonly IWorkingHourService _workingHourService;
        private readonly IDoctorService _doctorService;

        public WorkingHoursController(IWorkingHourService workingHourService, IDoctorService doctorService)
        {
            _workingHourService = workingHourService;
            _doctorService = doctorService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? doctorId)
        {
            var allDoctors = (await _doctorService.GetAllAsync()).ToList();
            int targetDoctorId;

            if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                if (!int.TryParse(User.FindFirstValue("DoctorId"), out targetDoctorId))
                    return Forbid();
            }
            else
            {
                targetDoctorId = doctorId ?? allDoctors.FirstOrDefault()?.DoctorId ?? 0;
            }

            var vm = new WorkingHoursPageViewModel
            {
                Doctor = allDoctors.FirstOrDefault(d => d.DoctorId == targetDoctorId),
                AllDoctors = allDoctors,
                WorkingHours = targetDoctorId > 0
                    ? (await _workingHourService.GetByDoctorIdAsync(targetDoctorId)).ToList()
                    : new List<WorkingHourDto>()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(CreateWorkingHourDto dto)
        {
            if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                if (!int.TryParse(User.FindFirstValue("DoctorId"), out int myDocId)) return Forbid();
                dto.DoctorId = myDocId;
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "يرجى التأكد من صحة بيانات ساعات العمل.";
                return RedirectToAction(nameof(Index), new { doctorId = dto.DoctorId });
            }

            try
            {
                await _workingHourService.AddWorkingHourAsync(dto);
                TempData["Success"] = $"تمت إضافة ميعاد عمل يوم {ArabicHelper.TranslateDay(dto.DayOfWeek)} بنجاح.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { doctorId = dto.DoctorId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int? doctorId)
        {
            if (User.IsInRole("Doctor") && !User.IsInRole("Admin"))
            {
                if (!int.TryParse(User.FindFirstValue("DoctorId"), out int myDocId)) return Forbid();
                var mine = await _workingHourService.GetByDoctorIdAsync(myDocId);
                if (!mine.Any(w => w.WorkingHourId == id)) return Forbid();
                doctorId = myDocId;
            }

            var ok = await _workingHourService.DeleteWorkingHourAsync(id);
            TempData[ok ? "Success" : "Error"] = ok ? "تم حذف ميعاد العمل بنجاح." : "الميعاد غير موجود.";
            return RedirectToAction(nameof(Index), new { doctorId });
        }
    }
}
