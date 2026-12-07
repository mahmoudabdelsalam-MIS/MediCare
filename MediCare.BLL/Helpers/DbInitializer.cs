using MediCare.DAL.Data;
using MediCare.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.BLL.Helpers
{
    /// <summary>
    /// بيملى الداتابيز ببيانات تجريبية عربية (Admin + موظف استقبال + تخصصات عربية + دكاترة + مواعيد شغل + مريض + حجز)
    /// </summary>
    public static class DbInitializer
    {
        public const string AdminEmail = "admin@medicare.com";
        public const string AdminPassword = "Admin@123";
        public const string ReceptionistEmail = "reception@medicare.com";
        public const string ReceptionistPassword = "Reception@123";
        public const string DoctorPassword = "Doctor@123";
        public const string PatientEmail = "patient@medicare.com";
        public const string PatientPassword = "Patient@123";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            await context.Database.MigrateAsync();

            await SeedAdminAndReceptionistAsync(context);
            var specializations = await SeedSpecializationsArabicAsync(context);
            await SeedDoctorsAsync(context, specializations);
            await SeedPatientAndAppointmentAsync(context);
        }

        private static async Task SeedAdminAndReceptionistAsync(ApplicationDbContext context)
        {
            if (!await context.ApplicationUsers.AnyAsync(u => u.Email == AdminEmail))
            {
                context.ApplicationUsers.Add(new ApplicationUser
                {
                    FullName = "مدير النظام",
                    Email = AdminEmail,
                    PasswordHash = PasswordHasher.HashPassword(AdminPassword),
                    Phone = "01000000000",
                    Role = "Admin",
                    AccountStatus = "Active",
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (!await context.ApplicationUsers.AnyAsync(u => u.Email == ReceptionistEmail))
            {
                context.ApplicationUsers.Add(new ApplicationUser
                {
                    FullName = "موظف الاستقبال",
                    Email = ReceptionistEmail,
                    PasswordHash = PasswordHasher.HashPassword(ReceptionistPassword),
                    Phone = "01099999999",
                    Role = "Receptionist",
                    AccountStatus = "Active",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await context.SaveChangesAsync();
        }

        private static async Task<Dictionary<string, Specialization>> SeedSpecializationsArabicAsync(ApplicationDbContext context)
        {
            var wanted = new (string OldEn, string ArName, string ArDesc)[]
            {
                ("Cardiology", "أمراض القلب والأوعية الدموية", "تشخيص وعلاج أمراض القلب وارتفاع ضغط الدم والشرايين"),
                ("Pediatrics", "طب الأطفال وحديثي الولادة", "رعاية شاملة للأطفال وحديثي الولادة ومتابعة النمو والتطعيمات"),
                ("Dermatology", "الأمراض الجلدية والتجميل", "علاج أمراض الجلد والحساسية والإكزيما والعلاج بالليزر"),
                ("Orthopedics", "جراحة العظام والمفاصل", "علاج آلام المفاصل والعمود الفقري وإصابات الملاعب"),
                ("Neurology", "المخ والأعصاب", "تشخيص وعلاج الصداع النصفي والتهاب الأعصاب واضطرابات النوم"),
                ("Internal Medicine", "الباطنة العامة والجهاز الهضمي", "علاج الأمراض الباطنية والسكري والغدد الصماء والجهاز الهضمي")
            };

            var existingAll = await context.Specializations.ToListAsync();

            foreach (var (oldEn, arName, arDesc) in wanted)
            {
                // تحويل أي تخصص إنجليزي قديم في قاعدة البيانات إلى العربي تلقائياً
                var oldMatch = existingAll.FirstOrDefault(s =>
                    string.Equals(s.Name, oldEn, StringComparison.OrdinalIgnoreCase));
                var arMatch = existingAll.FirstOrDefault(s => s.Name == arName);

                if (oldMatch != null && arMatch == null)
                {
                    oldMatch.Name = arName;
                    oldMatch.Description = arDesc;
                    context.Specializations.Update(oldMatch);
                }
                else if (arMatch == null)
                {
                    context.Specializations.Add(new Specialization
                    {
                        Name = arName,
                        Description = arDesc
                    });
                }
            }

            await context.SaveChangesAsync();
            return await context.Specializations.ToDictionaryAsync(s => s.Name);
        }

        private static async Task SeedDoctorsAsync(ApplicationDbContext context, Dictionary<string, Specialization> specs)
        {
            var doctors = new (string FullName, string Email, string Phone, string Spec, decimal Fee, int Years)[]
            {
                ("د. أحمد حسن", "dr.ahmed@medicare.com", "01011111111", "أمراض القلب والأوعية الدموية", 400m, 12),
                ("د. سارة مصطفى", "dr.sara@medicare.com", "01022222222", "طب الأطفال وحديثي الولادة", 300m, 8),
                ("د. عمر خالد", "dr.omar@medicare.com", "01033333333", "الأمراض الجلدية والتجميل", 350m, 10)
            };

            foreach (var d in doctors)
            {
                var existingUser = await context.ApplicationUsers.FirstOrDefaultAsync(u => u.Email == d.Email);
                if (existingUser != null)
                {
                    // تعريب الاسم لو كان محفوظ إنجليزي مسبقاً
                    if (existingUser.FullName.StartsWith("Dr.", StringComparison.OrdinalIgnoreCase))
                    {
                        existingUser.FullName = d.FullName;
                        context.ApplicationUsers.Update(existingUser);
                    }
                    continue;
                }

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
                        FullName = "محمد علي",
                        Email = PatientEmail,
                        PasswordHash = PasswordHasher.HashPassword(PatientPassword),
                        Phone = "01044444444",
                        Role = "Patient",
                        AccountStatus = "Active",
                        CreatedAt = DateTime.UtcNow
                    },
                    DateOfBirth = new DateOnly(1995, 5, 15),
                    Gender = "Male",
                    Address = "الإسكندرية، مصر",
                    EmergencyContact = "01055555555"
                };

                context.Patients.Add(patient);
                await context.SaveChangesAsync();
            }
            else if (patient.User.FullName == "Mohamed Ali")
            {
                patient.User.FullName = "محمد علي";
                patient.Address = "الإسكندرية، مصر";
                await context.SaveChangesAsync();
            }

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
