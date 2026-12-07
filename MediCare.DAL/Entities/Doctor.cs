using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.DAL.Entities
{
    public class Doctor
    {
        [Key]
        public int DoctorId { get; set; }

        // Foreign Keys
        public int UserId { get; set; }
        public int SpecializationId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(50, 1000, ErrorMessage = "سعر الكشف يجب أن يكون بين 50 و 1000 جنيه.")]
        public decimal ConsultationFee { get; set; }

        [Range(0, 60, ErrorMessage = "سنين الخبرة لازم تكون بين 0 و 60.")]
        public int YearsOfExperience { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation Properties
        public ApplicationUser User { get; set; } = null!;
        public Specialization Specialization { get; set; } = null!;
        public ICollection<WorkingHour> WorkingHours { get; set; } = new List<WorkingHour>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
        public ICollection<TreatmentPlan> TreatmentPlans { get; set; } = new List<TreatmentPlan>();
        public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
    }
}