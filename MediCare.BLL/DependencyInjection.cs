using MediCare.BLL.Services.Implementations;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Data;
using MediCare.DAL.Repositories.Implementations;
using MediCare.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.BLL
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddBusinessLogicLayer(this IServiceCollection services, IConfiguration configuration)
        {
            // تسجيل الداتابيز هنا في الـ BLL بدل Program.cs
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

            // تسجيل الـ UnitOfWork عشان أي Service تقدر تستخدمه
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // تسجيل كل الـ Services عشان الـ Controllers (Endpoints) تقدر تنادي عليها
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ISpecializationService, SpecializationService>();
            services.AddScoped<IDoctorService, DoctorService>();
            services.AddScoped<IPatientService, PatientService>();
            services.AddScoped<IAppointmentService, AppointmentService>();
            services.AddScoped<IWorkingHourService, WorkingHourService>();
            services.AddScoped<IMedicalRecordService, MedicalRecordService>();
            services.AddScoped<IPrescriptionService, PrescriptionService>();
            services.AddScoped<ITreatmentPlanService, TreatmentPlanService>();

            return services;
        }
    }
}