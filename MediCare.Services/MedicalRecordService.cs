using MediCare.Data;
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public class MedicalRecordService : IMedicalRecordService
{
    private readonly MediCareDbContext _dbContext;

    public MedicalRecordService(MediCareDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<MedicalRecordPatientLookup>> GetPatientsForUploadAsync()
    {
        return await _dbContext.Patients
            .AsNoTracking()
            .Join(
                _dbContext.Users.AsNoTracking(),
                patient => patient.UserId,
                user => user.Id,
                (patient, user) => new { Patient = patient, User = user })
            .OrderBy(item => item.Patient.FirstName)
            .ThenBy(item => item.Patient.LastName)
            .Select(item => new MedicalRecordPatientLookup(
                    item.Patient.Id,
                    item.Patient.FirstName + " " + item.Patient.LastName,
                    item.User.NationalId,
                    item.Patient.DateOfBirth,
                    item.Patient.Allergies))
            .ToListAsync();
    }

    public async Task<MedicalRecordUploadTargetResult> GetUploadTargetAsync(
        string nationalId,
        string doctorUserId)
    {
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(applicationUser => applicationUser.NationalId == nationalId);
        if (user == null)
            return new MedicalRecordUploadTargetResult(MedicalRecordUploadStatus.PatientNotFound);

        var patient = await _dbContext.Patients
            .FirstOrDefaultAsync(profile => profile.UserId == user.Id);
        if (patient == null)
            return new MedicalRecordUploadTargetResult(MedicalRecordUploadStatus.PatientProfileNotFound);

        var doctor = await _dbContext.Doctors
            .FirstOrDefaultAsync(profile => profile.UserId == doctorUserId);
        if (doctor == null)
            return new MedicalRecordUploadTargetResult(MedicalRecordUploadStatus.DoctorNotFound);

        return new MedicalRecordUploadTargetResult(
            MedicalRecordUploadStatus.Success,
            patient.Id,
            doctor.Id);
    }

    public async Task SaveRecordAsync(
        int patientId,
        int doctorId,
        string fileName,
        string relativePath,
        string? description)
    {
        var patientExists = await _dbContext.Patients.AnyAsync(patient => patient.Id == patientId);
        var doctorExists = await _dbContext.Doctors.AnyAsync(doctor => doctor.Id == doctorId);
        if (!patientExists || !doctorExists)
            throw new InvalidOperationException("The patient or doctor profile no longer exists.");

        _dbContext.MedicalRecords.Add(new MedicalRecord
        {
            PatientId = patientId,
            DoctorId = doctorId,
            FileName = fileName,
            FilePath = relativePath,
            Description = description ?? string.Empty,
            UploadedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<MedicalRecordSummary>> GetPatientRecordsAsync(string nationalId)
    {
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(applicationUser => applicationUser.NationalId == nationalId);
        if (user == null)
            return Array.Empty<MedicalRecordSummary>();

        var patient = await _dbContext.Patients
            .FirstOrDefaultAsync(profile => profile.UserId == user.Id);
        if (patient == null)
            return Array.Empty<MedicalRecordSummary>();

        return await _dbContext.MedicalRecords
            .Where(record => record.PatientId == patient.Id)
            .OrderByDescending(record => record.UploadedAt)
            .Select(record => new MedicalRecordSummary(
                record.Id,
                record.FileName,
                record.FilePath,
                record.Description,
                record.UploadedAt,
                _dbContext.Doctors
                    .Where(doctor => doctor.Id == record.DoctorId)
                    .Select(doctor => doctor.FirstName + " " + doctor.LastName)
                    .FirstOrDefault()))
            .ToListAsync();
    }

    public async Task<AuthorizedMedicalRecordResult?> GetAuthorizedRecordAsync(
        int recordId,
        string currentUserId,
        bool isDoctorOrAdmin)
    {
        var record = await _dbContext.MedicalRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == recordId);
        if (record == null)
            return null;

        if (isDoctorOrAdmin)
            return new AuthorizedMedicalRecordResult(true, record.FileName, record.FilePath);

        var patient = await _dbContext.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(profile => profile.UserId == currentUserId);
        if (patient == null || patient.Id != record.PatientId)
            return new AuthorizedMedicalRecordResult(false);

        return new AuthorizedMedicalRecordResult(true, record.FileName, record.FilePath);
    }
}
