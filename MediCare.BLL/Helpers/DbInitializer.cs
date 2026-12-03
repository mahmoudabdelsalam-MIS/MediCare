using MediCare.DAL.Data;
using MediCare.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.BLL.Helpers
{
    /// <summary>
    /// بيملى الداتابيز ببيانات تجريبية (Admin + تخصصات + دكاترة + مواعيد شغل + مريض + حجز) أول ما المشروع يشتغل.
    /// آمن للتشغيل أكتر من مرة: بيتأكد قبل كل إضافة إن البيانات مش موجودة.
    /// </summary>
    public static class DbInitializer
    {
        // بيانات الدخول التجريبية (للتجربة فقط - غيّرها قبل أى تسليم حقيقى)
        public const string AdminEmail = "admin@medicare.com";
        public const string AdminPassword = "Admin@123";
        public const string DoctorPassword = "Doctor@123";
        public const string PatientEmail = "patient@medicare.com";
        public const string PatientPassword = "Patient@123";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();

            // يطبق أى Migrations لسه متطبقتش (بيعمل الداتابيز لو مش موجودة)
            await context.Database.MigrateAsync();

            await SeedAdminAsync(context);
            var specializations = await SeedSpecializationsAsync(context);
            await SeedDoctorsAsync(context, specializations);
            await SeedPatientAndAppointmentAsync(context);
        }

        // ---------------------------------------------------------------- Admin
        private static async Task SeedAdminAsync(ApplicationDbContext context)
        {
            if (await context.ApplicationUsers.AnyAsync(u => u.Email == AdminEmail))
                return;

            context.ApplicationUsers.Add(new ApplicationUser
            {
                FullName = "System Admin",
                Email = AdminEmail,
                PasswordHash = PasswordHasher.HashPassword(AdminPassword),
                Phone = "01000000000",
                Role = "Admin",
                AccountStatus = "Active",
                CreatedAt = DateTime.UtcNow
            });

            await context.SaveChangesAsync();
        }

        // ------------------------------------------------------ Specializations
        private static async Task<Dictionary<string, Specialization>> SeedSpecializationsAsync(ApplicationDbContext context)
        {
            var wanted = new (string Name, string Description)[]
            {
                ("Cardiology", "Heart and blood vessel diseases"),
                ("Pediatrics", "Medical care for infants, children and adolescents"),
                ("Dermatology", "Skin, hair and nail conditions"),
                ("Orthopedics", "Bones, joints and muscles"),
                ("Neurology", "Brain, spinal cord and nervous system disorders"),
                ("Internal Medicine", "General adult medicine and chronic diseases")
            };

            var existingNames = await context.Specializations.Select(s => s.Name).ToListAsync();

            foreach (var (name, description) in wanted)
            {
                if (!existingNames.Contains(name))
                    context.Specializations.Add(new Specialization { Name = name, Description = description });
            }

            await context.SaveChangesAsync();

            return await context.Specializations.ToDictionaryAsync(s => s.Name);
        }

        // --------------------------------------------------------------- Doctors
        private static async Task SeedDoctorsAsync(ApplicationDbContext context, Dictionary<string, Specialization> specs)
        {
            var doctors = new (string FullName, string Email, string Phone, string Spec, decimal Fee, int Years)[]
            {
                ("Dr. Ahmed Hassan", "dr.ahmed@medicare.com", "01011111111", "Cardiology", 400m, 12),
                ("Dr. Sara Mostafa", "dr.sara@medicare.com", "01022222222", "Pediatrics", 300m, 8),
                ("Dr. Omar Khaled", "dr.omar@medicare.com", "01033333333", "Dermatology", 350m, 10)
            };

            foreach (var d in doctors)
            {
                if (await context.ApplicationUsers.AnyAsync(u => u.Email == d.Email))
                    continue;

                var doctor = new Doctor
                {
                    User = new ApplicationUser
                    {
                        FullName = d.FullName,
                        Email = d.Email,
                        PasswordHash = PasswordHasher.HashPassword(DoctorPassword),
                        Phone = d.Phone,
                        Role = "Doctor",
                        AccountStatus = "Active",
                        CreatedAt = DateTime.UtcNow
                    },
                    SpecializationId = specs[d.Spec].SpecializationId,
                    ConsultationFee = d.Fee,
                    YearsOfExperience = d.Years,
                    IsActive = true
                };

                // مواعيد الشغل: السبت والاثنين والأربعاء من 9 الصبح لـ 5 العصر، الكشف 30 دقيقة
                foreach (var day in new[] { "Saturday", "Monday", "Wednesday" })
                {
                    doctor.WorkingHours.Add(new WorkingHour
                    {
                        DayOfWeek = day,
                        StartTime = new TimeOnly(9, 0),
                        EndTime = new TimeOnly(17, 0),
                        SlotDurationMinutes = 30
                    });
                }

                context.Doctors.Add(doctor);
            }

            await context.SaveChangesAsync();
        }

        // ------------------------------------------- Patient + حجز تجريبى للدكتور الأول
        private static async Task SeedPatientAndAppointmentAsync(ApplicationDbContext context)
        {
            var patient = await context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.User.Email == PatientEmail);

            if (patient == null)
            {
                patient = new Patient
                {
                    User = new ApplicationUser
                    {
                        FullName = "Mohamed Ali",
                        Email = PatientEmail,
                        PasswordHash = PasswordHasher.HashPassword(PatientPassword),
                        Phone = "01044444444",
                        Role = "Patient",
                        AccountStatus = "Active",
                        CreatedAt = DateTime.UtcNow
                    },
                    DateOfBirth = new DateOnly(1995, 5, 15),
                    Gender = "Male",
                    Address = "Alexandria, Egypt",
                    EmergencyContact = "01055555555"
                };

                context.Patients.Add(patient);
                await context.SaveChangesAsync();
            }

            // حجز تجريبى واحد عشان نقدر نجرب كتابة الكشف والروشتة من غير ما نستنى باقى الفريق
            var firstDoctor = await context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.User.Email == "dr.ahmed@medicare.com");

            if (firstDoctor != null && !await context.Appointments.AnyAsync(a => a.PatientId == patient.PatientId))
            {
                context.Appointments.Add(new Appointment
                {
                    PatientId = patient.PatientId,
                    DoctorId = firstDoctor.DoctorId,
                    AppointmentDate = DateOnly.FromDateTime(DateTime.Today),
                    StartTime = new TimeOnly(10, 0),
                    EndTime = new TimeOnly(10, 30),
                    Status = "Scheduled"
                });

                await context.SaveChangesAsync();
            }
        }
    }
}
