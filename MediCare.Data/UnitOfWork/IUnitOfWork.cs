using MediCare.Data.Repositories;
using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Data.Entities;

namespace MediCare.Data.UnitOfWork
{
    public interface IUnitOfWork
    {
        IGenericRepository<Doctor> Doctors { get; }
        IGenericRepository<Patient> Patients { get; }
        IGenericRepository<Appointment> Appointments { get; }
        IGenericRepository<MedicalRecord> MedicalRecords { get; }
        IGenericRepository<MedicalSpecialization> MedicalSpecializations { get; }
        Task<ApplicationUser?> GetApplicationUserByIdAsync(string userId);
        Task<bool> ApplicationUserNationalIdExistsAsync(string nationalId);
        Task<int> SaveAsync();
    }
}

