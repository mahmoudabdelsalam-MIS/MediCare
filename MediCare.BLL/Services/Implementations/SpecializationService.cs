using MediCare.BLL.DTOs;
using MediCare.BLL.Services.Interfaces;
using MediCare.DAL.Entities;
using MediCare.DAL.Repositories.Interfaces;

namespace MediCare.BLL.Services.Implementations
{
    public class SpecializationService : ISpecializationService
    {
        private readonly IUnitOfWork _unitOfWork;

        public SpecializationService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<SpecializationDto>> GetAllAsync()
        {
            // بنجيب كل التخصصات ومعاها الدكاترة بتوع كل تخصص عشان نعدهم
            var specs = await _unitOfWork.Specializations.GetAllAsync(s => s.Doctors);

            return specs.Select(s => new SpecializationDto
            {
                SpecializationId = s.SpecializationId,
                Name = s.Name,
                Description = s.Description,
                DoctorsCount = s.Doctors.Count
            });
        }

        public async Task<SpecializationDto?> GetByIdAsync(int id)
        {
            var spec = await _unitOfWork.Specializations.FirstOrDefaultAsync(
                s => s.SpecializationId == id, s => s.Doctors);

            if (spec == null) return null;

            return new SpecializationDto
            {
                SpecializationId = spec.SpecializationId,
                Name = spec.Name,
                Description = spec.Description,
                DoctorsCount = spec.Doctors.Count
            };
        }

        public async Task<SpecializationDto> CreateAsync(CreateSpecializationDto dto)
        {
            var name = (dto.Name ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
                throw new Exception("اسم التخصص مطلوب.");

            // مفيش تخصصين بنفس الاسم
            var duplicate = await _unitOfWork.Specializations.FirstOrDefaultAsync(s => s.Name == name);
            if (duplicate != null)
                throw new Exception("في تخصص بنفس الاسم بالفعل.");

            var spec = new Specialization
            {
                Name = name,
                Description = dto.Description
            };

            await _unitOfWork.Specializations.AddAsync(spec);
            await _unitOfWork.CompleteAsync();

            return new SpecializationDto
            {
                SpecializationId = spec.SpecializationId,
                Name = spec.Name,
                Description = spec.Description,
                DoctorsCount = 0
            };
        }

        public async Task<bool> UpdateAsync(int id, CreateSpecializationDto dto)
        {
            var spec = await _unitOfWork.Specializations.GetByIdAsync(id);
            if (spec == null) return false;

            var name = (dto.Name ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
                throw new Exception("اسم التخصص مطلوب.");

            var duplicate = await _unitOfWork.Specializations.FirstOrDefaultAsync(s => s.Name == name && s.SpecializationId != id);
            if (duplicate != null)
                throw new Exception("في تخصص بنفس الاسم بالفعل.");

            spec.Name = name;
            spec.Description = dto.Description;

            _unitOfWork.Specializations.Update(spec);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var spec = await _unitOfWork.Specializations.GetByIdAsync(id);
            if (spec == null) return false;

            // مينفعش نمسح تخصص فيه دكاترة (كان بيمسحهم معاه)
            var doctors = await _unitOfWork.Doctors.FindAsync(d => d.SpecializationId == id);
            if (doctors.Any())
                throw new Exception("مينفعش تمسح تخصص فيه دكاترة. انقل الدكاترة لتخصص تاني الأول.");

            _unitOfWork.Specializations.Delete(spec);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}