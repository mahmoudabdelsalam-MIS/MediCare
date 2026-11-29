using MediCare.DAL.Entities;

namespace MediCare.DAL.Repositories.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IGenericRepository<ApplicationUser> Users { get; }
        IGenericRepository<Specialization> Specializations { get; }
        IGenericRepository<Patient> Patients { get; }
        IGenericRepository<Doctor> Doctors { get; }
        IGenericRepository<Appointment> Appointments { get; }
        IGenericRepository<WorkingHour> WorkingHours { get; }
        IGenericRepository<MedicalRecord> MedicalRecords { get; }
        IGenericRepository<QueueTicket> QueueTickets { get; }
        IGenericRepository<Prescription> Prescriptions { get; }
        IGenericRepository<TreatmentPlan> TreatmentPlans { get; }

        Task<int> CompleteAsync();
    }
}