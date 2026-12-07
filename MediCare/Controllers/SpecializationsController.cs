using MediCare.BLL.DTOs;
using MediCare.BLL.Helpers;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Data;
using MediCare.DAL.Entities;
using MediCare.Models;
using MediCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SpecializationsController : Controller
    {
        private readonly ISpecializationService _specializationService;
        private readonly IDoctorService _doctorService;
        private readonly IPatientService _patientService;
        private readonly IAppointmentService _appointmentService;
        private readonly SiteContentService _siteContent;
        private readonly ApplicationDbContext _db;

        public SpecializationsController(
            ISpecializationService specializationService,
            IDoctorService doctorService,
            IPatientService patientService,
            IAppointmentService appointmentService,
            SiteContentService siteContent,
            ApplicationDbContext db)
        {
            _specializationService = specializationService;
            _doctorService = doctorService;
            _patientService = patientService;
            _appointmentService = appointmentService;
            _siteContent = siteContent;
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var vm = new AdminDashboardViewModel
            {
                Specializations = (await _specializationService.GetAllAsync()).ToList(),
                Doctors = (await _doctorService.GetAllAsync()).ToList(),
                Patients = (await _patientService.GetAllAsync()).ToList(),
                Appointments = (await _appointmentService.GetAllAsync()).OrderByDescending(a => a.AppointmentDate).ToList(),
                SiteContent = _siteContent.GetAll()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateSpecializationDto dto)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "اسم التخصص مطلوب.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                await _specializationService.CreateAsync(dto);
                TempData["Success"] = $"تمت إضافة تخصص {dto.Name} بنجاح.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var ok = await _specializationService.DeleteAsync(id);
                TempData[ok ? "Success" : "Error"] = ok ? "تم حذف التخصص بنجاح." : "التخصص غير موجود.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // إضافة موظف استقبال من لوحة الأدمن
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateReceptionist(string fullName, string email, string password, string? phone)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                TempData["Error"] = "يرجى إدخال الاسم والبريد وكلمة مرور لا تقل عن 6 أحرف.";
                return RedirectToAction(nameof(Index));
            }

            if (await _db.ApplicationUsers.AnyAsync(u => u.Email == email.Trim()))
            {
                TempData["Error"] = "هذا البريد الإلكتروني مسجل مسبقاً.";
                return RedirectToAction(nameof(Index));
            }

            _db.ApplicationUsers.Add(new ApplicationUser
            {
                FullName = fullName.Trim(),
                Email = email.Trim(),
                PasswordHash = PasswordHasher.HashPassword(password),
                Phone = phone?.Trim(),
                Role = "Receptionist",
                AccountStatus = "Active",
                CreatedAt = DateTime.Now
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = $"تم إنشاء حساب موظف الاستقبال ({fullName}) بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        // إرسال إشعارات للمرضى أو الأطباء أو الجميع
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SendNotification(string title, string message, string targetRole)
        {
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(message))
            {
                TempData["Error"] = "يرجى إدخال عنوان ونص الإشعار.";
                return RedirectToAction(nameof(Index));
            }

            _siteContent.AddNotification(title, message, targetRole);
            TempData["Success"] = "تم إرسال الإشعار بنجاح وسيظهر للمستخدمين المستهدفين فوراً.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteNotification(string id)
        {
            _siteContent.DeleteNotification(id);
            TempData["Success"] = "تم حذف الإشعار.";
            return RedirectToAction(nameof(Index));
        }

        // إدارة شركائنا
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SavePartner(string? id, string name, string tag, string icon)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "يرجى إدخال اسم العيادة الشريكة.";
                return RedirectToAction(nameof(Index));
            }
            _siteContent.SavePartner(id, name, tag ?? "شريك طبي معتمد", icon);
            TempData["Success"] = "تم حفظ بيانات الشريك الطبي بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeletePartner(string id)
        {
            _siteContent.DeletePartner(id);
            TempData["Success"] = "تم حذف الشريك من القائمة.";
            return RedirectToAction(nameof(Index));
        }

        // إدارة الأسئلة الشائعة
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveFaq(string? id, string question, string answer)
        {
            if (string.IsNullOrWhiteSpace(question) || string.IsNullOrWhiteSpace(answer))
            {
                TempData["Error"] = "يرجى إدخال السؤال والإجابة.";
                return RedirectToAction(nameof(Index));
            }
            _siteContent.SaveFaq(id, question, answer);
            TempData["Success"] = "تم حفظ السؤال الشائع بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteFaq(string id)
        {
            _siteContent.DeleteFaq(id);
            TempData["Success"] = "تم حذف السؤال الشائع.";
            return RedirectToAction(nameof(Index));
        }

        // إدارة آراء المرضى
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveTestimonial(string? id, string name, string role, string tag, string rating, string quote)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(quote))
            {
                TempData["Error"] = "يرجى إدخال اسم المريض ونص التقييم.";
                return RedirectToAction(nameof(Index));
            }
            _siteContent.SaveTestimonial(id, name, role ?? "مريض بالعيادة", tag ?? "تقييم موثق", rating, quote);
            TempData["Success"] = "تم حفظ رأي المريض بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteTestimonial(string id)
        {
            _siteContent.DeleteTestimonial(id);
            TempData["Success"] = "تم حذف التقييم.";
            return RedirectToAction(nameof(Index));
        }
    }
}
