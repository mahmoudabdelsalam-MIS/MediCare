using System.Data;
using MediCare.DAL.Data;
using MediCare.DAL.Entities;
using MediCare.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MediCare.DAL.Repositories.Implementations
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        public IGenericRepository<ApplicationUser> Users { get; private set; }
        public IGenericRepository<Specialization> Specializations { get; private set; }
        public IGenericRepository<Patient> Patients { get; private set; }
        public IGenericRepository<Doctor> Doctors { get; private set; }
        public IGenericRepository<Appointment> Appointments { get; private set; }
        public IGenericRepository<WorkingHour> WorkingHours { get; private set; }
        public IGenericRepository<MedicalRecord> MedicalRecords { get; private set; }
        public IGenericRepository<QueueTicket> QueueTickets { get; private set; }
        public IGenericRepository<Prescription> Prescriptions { get; private set; }
        public IGenericRepository<TreatmentPlan> TreatmentPlans { get; private set; }

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;

            Users = new GenericRepository<ApplicationUser>(_context);
            Specializations = new GenericRepository<Specialization>(_context);
            Patients = new GenericRepository<Patient>(_context);
            Doctors = new GenericRepository<Doctor>(_context);
            Appointments = new GenericRepository<Appointment>(_context);
            WorkingHours = new GenericRepository<WorkingHour>(_context);
            MedicalRecords = new GenericRepository<MedicalRecord>(_context);
            QueueTickets = new GenericRepository<QueueTicket>(_context);
            Prescriptions = new GenericRepository<Prescription>(_context);
            TreatmentPlans = new GenericRepository<TreatmentPlan>(_context);
        }

        public async Task<int> CompleteAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public async Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.Serializable)
        {
            // بنفتح الترنزكشن بعزل Serializable عشان أرقام الطابور ما تتكررش لو اتنين حجزوا في نفس اللحظة
            return await _context.Database.BeginTransactionAsync(isolationLevel);
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}