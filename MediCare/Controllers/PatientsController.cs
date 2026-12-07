using System.Security.Claims;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Data;
using MediCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Controllers
{
    [Authorize]
    public class PatientsController : Controller
    {
        private readonly IPatientService _patientService;
        private readonly IAppointmentService _appointmentService;
        private readonly IMedicalRecordService _medicalRecordService;
        private readonly IPrescriptionService _prescriptionService;
        private readonly ApplicationDbContext _db;

        public PatientsController(
            IPatientService patientService,
            IAppointmentService appointmentService,
            IMedicalRecordService medicalRecordService,
            IPrescriptionService prescriptionService,
            ApplicationDbContext db)
        {
            _patientService = patientService;
            _appointmentService = appointmentService;
            _medicalRecordService = medicalRecordService;
            _prescriptionService = prescriptionService;
            _db = db;
        }

        [Authorize(Roles = "Admin,Doctor")]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var patients = (await _patientService.GetAllAsync()).ToList();
            return View(patients);
        }

        [HttpGet]
        public async Task<IActionResult> Profile(int? id)
        {
            var currentUserId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
            var currentUser = await _db.ApplicationUsers.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == currentUserId);
            if (currentUser == null) return RedirectToAction("Login", "Account");

            var vm = new PatientProfileViewModel
            {
                UserId = currentUser.UserId,
                FullName = currentUser.FullName,
                Phone = currentUser.Phone ?? "",
                Role = currentUser.Role
            };

            int? targetPatientId = null;
            if (User.IsInRole("Patient"))
            {
                if (int.TryParse(User.FindFirstValue("PatientId"), out var pid)) targetPatientId = pid;
            }
            else if (id.HasValue && (User.IsInRole("Admin") || User.IsInRole("Doctor")))
            {
                targetPatientId = id.Value;
            }

            if (targetPatientId.HasValue)
            {
                vm.Patient = await _patientService.GetByIdAsync(targetPatientId.Value);
                if (vm.Patient != null)
                {
                    vm.FullName = vm.Patient.FullName;
                    vm.Phone = vm.Patient.Phone ?? "";
                    vm.Appointments = (await _appointmentService.GetByPatientIdAsync(targetPatientId.Value)).ToList();
                    vm.Records = (await _medicalRecordService.GetByPatientIdAsync(targetPatientId.Value)).ToList();
                    vm.Prescriptions = (await _prescriptionService.GetByPatientIdAsync(targetPatientId.Value)).ToList();
                }
            }

            return View(vm);
        }

        // تعديل بياناتي الشخصية (للمريض ولأي مستخدم مسجل)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(
            string fullName,
            string? phone,
            DateOnly? dateOfBirth,
            string? gender,
            string? address,
            string? emergencyContact)
        {
            if (string.IsNullOrWhiteSpace(fullName))
            {
                TempData["Error"] = "الاسم الكامل مطلوب ولا يمكن تركه فارغاً.";
                return RedirectToAction(nameof(Profile));
            }

            var currentUserId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
            var user = await _db.ApplicationUsers.Include(u => u.Patient).FirstOrDefaultAsync(u => u.UserId == currentUserId);
            if (user == null)
            {
                TempData["Error"] = "لم يتم العثور على الحساب.";
                return RedirectToAction(nameof(Profile));
            }

            try
            {
                user.FullName = fullName.Trim();
                user.Phone = phone?.Trim();

                if (user.Patient != null)
                {
                    if (dateOfBirth.HasValue && dateOfBirth.Value < DateOnly.FromDateTime(DateTime.Today))
                        user.Patient.DateOfBirth = dateOfBirth.Value;
                    user.Patient.Gender = gender;
                    user.Patient.Address = address?.Trim();
                    user.Patient.EmergencyContact = emergencyContact?.Trim();
                }

                await _db.SaveChangesAsync();
                TempData["Success"] = "تم تحديث بياناتك الشخصية بنجاح!";
            }
            catch (Exception)
            {
                TempData["Error"] = "تعذر حفظ التعديلات، تأكد من صحة البيانات المدخلة.";
            }

            return RedirectToAction(nameof(Profile));
        }
    }
}
