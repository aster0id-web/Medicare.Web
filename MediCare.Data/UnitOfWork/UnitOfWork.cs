
using System.Threading.Tasks;
using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly MediCareDbContext _context;
        public IGenericRepository<Doctor> Doctors { get; private set; }
        public IGenericRepository<Patient> Patients { get; private set; }
        public IGenericRepository<Appointment> Appointments { get; private set; }
        public IGenericRepository<MedicalSpecialization> MedicalSpecializations { get; private set; }
        public IGenericRepository<MedicalRecord> MedicalRecords { get; private set; }

        public UnitOfWork(MediCareDbContext context)
        {
            _context = context;
            Doctors = new GenericRepository<Doctor>(_context);
            Patients = new GenericRepository<Patient>(_context);
            Appointments = new GenericRepository<Appointment>(_context);
            MedicalSpecializations = new GenericRepository<MedicalSpecialization>(_context);
            MedicalRecords = new GenericRepository<MedicalRecord>(_context);
        }

        public Task<int> SaveAsync()
        {
            return _context.SaveChangesAsync();
        }

        public Task<ApplicationUser?> GetApplicationUserByIdAsync(string userId)
        {
            return _context.Users.FindAsync(userId).AsTask();
        }

        public Task<bool> ApplicationUserNationalIdExistsAsync(string nationalId)
        {
            return _context.Users.AnyAsync(user => user.NationalId == nationalId);
        }
    }
}

