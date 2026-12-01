using MediCare.Data;
using MediCare.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web;

public static class DbSeeder
{
    private const string ModelSeedPasswordHashPlaceholder = "AQAAAAEAACcQAAAAEMOCK_PASSWORD_HASH_PLACEHOLDER";
    private const string AdminRole = "Admin";
    private const string DoctorRole = "Doctor";
    private const string PatientRole = "Patient";

    private static readonly string[] Roles = ["Admin", "Doctor", "Patient"];

    private static readonly (string Name, string Description)[] Specializations =
    [
        ("Cardiology", "Heart and cardiovascular care"),
        ("Orthopedics", "Bone, joint, and musculoskeletal care"),
        ("Pediatrics", "Medical care for infants, children, and adolescents"),
        ("Internal Medicine", "Adult primary and internal medical care"),
        ("Dermatology", "Skin, hair, and nail care")
    ];

    private static readonly UserSeed Admin = new(
        "Admin", "MediCare", "admin@medicare.com", "@Admin1206", "10000000000001");

    private static readonly DoctorSeed[] Doctors =
    [
        new(new("Jana", "Mohamed", "jana.mohamed@medicare.com", "@Jana1206", "20000000000001"), "Cardiology", 500m, "Sunday,Monday,Tuesday,Wednesday,Thursday", new(9, 0, 0), new(17, 0, 0)),
        new(new("Kamal", "Zaki", "kamal.zaki@medicare.com", "@Kamal1206", "20000000000002"), "Orthopedics", 450m, "Sunday,Monday,Tuesday,Wednesday,Thursday", new(10, 0, 0), new(18, 0, 0)),
        new(new("Arwa", "Waleed", "arwa.waleed@medicare.com", "@Arwa1206", "20000000000003"), "Pediatrics", 350m, "Saturday,Sunday,Monday,Tuesday,Wednesday", new(9, 0, 0), new(15, 0, 0)),
        new(new("Shehab", "Ahmed", "shehab.ahmed@medicare.com", "@Shehab1206", "20000000000004"), "Internal Medicine", 400m, "Sunday,Monday,Tuesday,Wednesday,Thursday", new(8, 0, 0), new(16, 0, 0)),
        new(new("Ziad", "Negm", "ziad.negm@medicare.com", "@Ziad1206", "20000000000005"), "Dermatology", 550m, "Sunday,Monday,Tuesday,Wednesday,Thursday", new(11, 0, 0), new(19, 0, 0)),
        new(new("Nourhan", "Tarek", "nourhan.tarek@medicare.com", "@Nourhan1206", "20000000000006"), "Cardiology", 600m, "Saturday,Sunday,Monday,Tuesday,Wednesday", new(9, 0, 0), new(17, 0, 0))
    ];

    private static readonly PatientSeed[] Patients =
    [
        new(new("Yassin", "Ghanim", "yassin.ghanim@medicare.com", "@Yassin1206", "30000000000001"), new DateTime(1994, 4, 12), "Mild seasonal asthma; appendectomy (2016).", "Penicillin"),
        new(new("Tantawi", "Mohamed", "tantawi.mohamed@medicare.com", "@Tantawi1206", "30000000000002"), new DateTime(1986, 9, 22), "Hypertension (managed with lifestyle and diet); prior right knee meniscus strain.", "None known"),
        new(new("Seif", "Elma3ellem", "seif.elma3ellem@medicare.com", "@Seif1206", "30000000000003"), new DateTime(2004, 1, 5), "Childhood eczema (resolved).", "Dust mites, pollen"),
        new(new("Lamy", "Mohamed", "lamy.mohamed@medicare.com", "@Lamy1206", "30000000000004"), new DateTime(1997, 11, 18), "Iron-deficiency anemia (resolved 2023).", "Sulfa drugs"),
        new(new("Elsabagh", "Yousef", "elsabagh.yousef@medicare.com", "@Elsabagh1206", "30000000000005"), new DateTime(1989, 6, 30), "Atopic dermatitis; no prior surgeries.", "Fragrances, latex"),
        new(new("Shaker", "Hamed", "shaker.hamed@medicare.com", "@Shaker1206", "30000000000006"), new DateTime(1992, 3, 8), "Borderline elevated blood pressure; family history of Type 2 diabetes.", "Shellfish"),
        new(new("Mariam", "Hassan", "mariam.hassan@medicare.com", "@Mariam1206", "30000000000007"), new DateTime(2001, 12, 11), "Occasional benign palpitations; normal baseline ECG.", "None known"),
        new(new("Omar", "Khaled", "omar.khaled@medicare.com", "@Omar1206", "30000000000008"), new DateTime(1983, 5, 27), "Lower back lumbar disc bulge (2021); physical therapy.", "Ibuprofen (NSAIDs)")
    ];

    private static readonly AppointmentSeed[] Appointments =
    [
        new("jana.mohamed@medicare.com", "yassin.ghanim@medicare.com", -1, TimeSpan.FromHours(9), AppointmentStatus.Completed, "Routine ECG follow-up"),
        new("kamal.zaki@medicare.com", "tantawi.mohamed@medicare.com", -1, TimeSpan.FromHours(9.5), AppointmentStatus.Completed, "Knee pain assessment"),
        new("arwa.waleed@medicare.com", "seif.elma3ellem@medicare.com", -2, TimeSpan.FromHours(10), AppointmentStatus.Completed, "Pediatric wellness review"),
        new("shehab.ahmed@medicare.com", "lamy.mohamed@medicare.com", -3, TimeSpan.FromHours(10.5), AppointmentStatus.Completed, "Annual checkup"),
        new("ziad.negm@medicare.com", "elsabagh.yousef@medicare.com", -4, TimeSpan.FromHours(11), AppointmentStatus.Completed, "Dermatology follow-up"),
        new("nourhan.tarek@medicare.com", "shaker.hamed@medicare.com", -5, TimeSpan.FromHours(13.5), AppointmentStatus.Completed, "Blood pressure follow-up"),
        new("jana.mohamed@medicare.com", "mariam.hassan@medicare.com", -6, TimeSpan.FromHours(14), AppointmentStatus.Completed, "Cardiac consultation"),
        new("kamal.zaki@medicare.com", "omar.khaled@medicare.com", -7, TimeSpan.FromHours(15), AppointmentStatus.Completed, "Mobility assessment"),
        new("arwa.waleed@medicare.com", "yassin.ghanim@medicare.com", 1, TimeSpan.FromHours(9), AppointmentStatus.Scheduled, "Wellness visit"),
        new("shehab.ahmed@medicare.com", "tantawi.mohamed@medicare.com", 2, TimeSpan.FromHours(9.5), AppointmentStatus.Scheduled, "Annual checkup"),
        new("ziad.negm@medicare.com", "seif.elma3ellem@medicare.com", 3, TimeSpan.FromHours(10), AppointmentStatus.Scheduled, "Dermatology follow-up"),
        new("nourhan.tarek@medicare.com", "lamy.mohamed@medicare.com", 4, TimeSpan.FromHours(10.5), AppointmentStatus.Scheduled, "Routine ECG follow-up"),
        new("jana.mohamed@medicare.com", "elsabagh.yousef@medicare.com", 5, TimeSpan.FromHours(11), AppointmentStatus.Scheduled, "Cardiology consultation"),
        new("kamal.zaki@medicare.com", "shaker.hamed@medicare.com", 6, TimeSpan.FromHours(13.5), AppointmentStatus.Scheduled, "Knee pain assessment"),
        new("shehab.ahmed@medicare.com", "omar.khaled@medicare.com", 6, TimeSpan.FromHours(15), AppointmentStatus.Cancelled, "General medicine consultation"),
        new("ziad.negm@medicare.com", "yassin.ghanim@medicare.com", 7, TimeSpan.FromHours(15.5), AppointmentStatus.Cancelled, "Skin rash consultation")
    ];

    private static readonly MedicalRecordSeed[] MedicalRecords =
    [
        new("yassin.ghanim@medicare.com", "jana.mohamed@medicare.com", "Initial Lab Results & Clinical Summary"),
        new("tantawi.mohamed@medicare.com", "kamal.zaki@medicare.com", "Orthopedic assessment and treatment plan"),
        new("seif.elma3ellem@medicare.com", "arwa.waleed@medicare.com", "Pediatric wellness and immunization summary"),
        new("lamy.mohamed@medicare.com", "shehab.ahmed@medicare.com", "Annual physical examination summary"),
        new("elsabagh.yousef@medicare.com", "ziad.negm@medicare.com", "Dermatology assessment and skin care plan"),
        new("shaker.hamed@medicare.com", "nourhan.tarek@medicare.com", "Blood pressure screening results"),
        new("mariam.hassan@medicare.com", "jana.mohamed@medicare.com", "Cardiac consultation and ECG summary"),
        new("omar.khaled@medicare.com", "kamal.zaki@medicare.com", "Mobility assessment and follow-up plan")
    ];

    public static async Task SeedAsync(IServiceProvider scopedServiceProvider)
    {
        var dbContext = scopedServiceProvider.GetRequiredService<MediCareDbContext>();
        var roleManager = scopedServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scopedServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var roleName in Roles)
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            EnsureSucceeded(result, $"Creating role '{roleName}'");
        }

        var existingNames = await dbContext.MedicalSpecializations
            .Select(specialization => specialization.Name)
            .ToListAsync();
        var existingNameSet = existingNames.ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var specialization in Specializations)
        {
            if (existingNameSet.Add(specialization.Name))
            {
                dbContext.MedicalSpecializations.Add(new MedicalSpecialization
                {
                    Name = specialization.Name,
                    Description = specialization.Description
                });
            }
        }

        await dbContext.SaveChangesAsync();

        var legacySeededRecords = await dbContext.MedicalRecords
            .Where(record => record.FilePath == "/uploads/records/sample-record.pdf")
            .ToListAsync();
        if (legacySeededRecords.Count > 0)
        {
            foreach (var legacyRecord in legacySeededRecords)
                legacyRecord.FilePath = "sample-record.pdf";
            await dbContext.SaveChangesAsync();
        }

        if (!await IsDemoDatabaseAsync(dbContext))
            return;

        await EnsureUserAsync(dbContext, userManager, Admin, AdminRole);
        var doctorUsers = new Dictionary<string, ApplicationUser>(StringComparer.OrdinalIgnoreCase);
        foreach (var doctor in Doctors)
        {
            doctorUsers[doctor.User.Email] = await EnsureUserAsync(
                dbContext, userManager, doctor.User, DoctorRole);
        }

        var patientUsers = new Dictionary<string, ApplicationUser>(StringComparer.OrdinalIgnoreCase);
        foreach (var patient in Patients)
        {
            patientUsers[patient.User.Email] = await EnsureUserAsync(
                dbContext, userManager, patient.User, PatientRole);
        }

        await EnsureProfilesAsync(dbContext, doctorUsers, patientUsers);
        await EnsureAppointmentsAndMedicalRecordsAsync(dbContext, doctorUsers, patientUsers);
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"{operation} failed: {errors}");
        }
    }

    private static async Task<bool> IsDemoDatabaseAsync(MediCareDbContext dbContext)
    {
        var demoEmails = Doctors.Select(doctor => doctor.User.Email)
            .Concat(Patients.Select(patient => patient.User.Email))
            .Append(Admin.Email)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingEmails = await dbContext.Users.Select(user => user.Email).ToListAsync();
        return existingEmails.All(email => email != null && demoEmails.Contains(email));
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        MediCareDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        UserSeed seed,
        string role)
    {
        var user = await userManager.FindByEmailAsync(seed.Email);
        var nationalIdOwner = await dbContext.Users
            .FirstOrDefaultAsync(existingUser => existingUser.NationalId == seed.NationalId);
        if (nationalIdOwner != null && (user == null || nationalIdOwner.Id != user.Id))
        {
            throw new InvalidOperationException($"NationalId {seed.NationalId} is already assigned to another user.");
        }

        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = seed.Email,
                Email = seed.Email,
                EmailConfirmed = true,
                NationalId = seed.NationalId
            };
            EnsureSucceeded(await userManager.CreateAsync(user, seed.Password), $"Creating user '{seed.Email}'");
        }
        else
        {
            var userChanged = false;
            if (user.NationalId != seed.NationalId)
            {
                user.NationalId = seed.NationalId;
                userChanged = true;
            }

            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                userChanged = true;
            }

            if (userChanged)
                EnsureSucceeded(await userManager.UpdateAsync(user), $"Updating user '{seed.Email}'");

            if (user.PasswordHash == ModelSeedPasswordHashPlaceholder)
            {
                EnsureSucceeded(await userManager.RemovePasswordAsync(user), $"Removing placeholder password for '{seed.Email}'");
                EnsureSucceeded(await userManager.AddPasswordAsync(user, seed.Password), $"Setting password for '{seed.Email}'");
            }
            else if (!await userManager.HasPasswordAsync(user))
            {
                EnsureSucceeded(await userManager.AddPasswordAsync(user, seed.Password), $"Setting password for '{seed.Email}'");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
            EnsureSucceeded(await userManager.AddToRoleAsync(user, role), $"Adding '{seed.Email}' to role '{role}'");

        return user;
    }

    private static async Task EnsureProfilesAsync(
        MediCareDbContext dbContext,
        IReadOnlyDictionary<string, ApplicationUser> doctorUsers,
        IReadOnlyDictionary<string, ApplicationUser> patientUsers)
    {
        var specializations = (await dbContext.MedicalSpecializations.ToListAsync())
            .ToDictionary(specialization => specialization.Name, specialization => specialization.Id,
                StringComparer.OrdinalIgnoreCase);

        foreach (var doctorSeed in Doctors)
        {
            if (!specializations.TryGetValue(doctorSeed.Specialization, out var specializationId))
                throw new InvalidOperationException($"Specialization '{doctorSeed.Specialization}' was not found.");

            var user = doctorUsers[doctorSeed.User.Email];
            var doctor = await dbContext.Doctors.FirstOrDefaultAsync(profile => profile.UserId == user.Id);
            if (doctor == null)
            {
                dbContext.Doctors.Add(new Doctor
                {
                    UserId = user.Id,
                    FirstName = doctorSeed.User.FirstName,
                    LastName = doctorSeed.User.LastName,
                    SpecializationId = specializationId,
                    ConsultationFee = doctorSeed.ConsultationFee,
                    AvailableDays = doctorSeed.AvailableDays,
                    StartTime = doctorSeed.StartTime,
                    EndTime = doctorSeed.EndTime
                });
            }
            else
            {
                if (doctor.ConsultationFee == 0)
                    doctor.ConsultationFee = doctorSeed.ConsultationFee;
                if (string.IsNullOrWhiteSpace(doctor.AvailableDays))
                    doctor.AvailableDays = doctorSeed.AvailableDays;
                if (doctor.StartTime == TimeSpan.Zero)
                    doctor.StartTime = doctorSeed.StartTime;
                if (doctor.EndTime == TimeSpan.Zero)
                    doctor.EndTime = doctorSeed.EndTime;
            }
        }

        foreach (var patientSeed in Patients)
        {
            var user = patientUsers[patientSeed.User.Email];
            var patient = await dbContext.Patients.FirstOrDefaultAsync(p => p.UserId == user.Id);
            if (patient == null)
            {
                dbContext.Patients.Add(new Patient
                {
                    UserId = user.Id,
                    FirstName = patientSeed.User.FirstName,
                    LastName = patientSeed.User.LastName,
                    DateOfBirth = patientSeed.DateOfBirth,
                    MedicalHistory = patientSeed.MedicalHistory,
                    Allergies = patientSeed.Allergies
                });
            }
            else
            {
                if (string.IsNullOrWhiteSpace(patient.MedicalHistory))
                    patient.MedicalHistory = patientSeed.MedicalHistory;
                if (string.IsNullOrWhiteSpace(patient.Allergies))
                    patient.Allergies = patientSeed.Allergies;
            }
        }

        await dbContext.SaveChangesAsync();
    }

    private static async Task EnsureAppointmentsAndMedicalRecordsAsync(
        MediCareDbContext dbContext,
        IReadOnlyDictionary<string, ApplicationUser> doctorUsers,
        IReadOnlyDictionary<string, ApplicationUser> patientUsers)
    {
        var doctors = await dbContext.Doctors.ToListAsync();
        var patients = await dbContext.Patients.ToListAsync();
        var doctorsByEmail = doctorUsers.ToDictionary(
            pair => pair.Key,
            pair => doctors.First(doctor => doctor.UserId == pair.Value.Id),
            StringComparer.OrdinalIgnoreCase);
        var patientsByEmail = patientUsers.ToDictionary(
            pair => pair.Key,
            pair => patients.First(patient => patient.UserId == pair.Value.Id),
            StringComparer.OrdinalIgnoreCase);
        var existingAppointments = await dbContext.Appointments.ToListAsync();
        var today = DateTime.Today;

        foreach (var appointmentSeed in Appointments)
        {
            var doctor = doctorsByEmail[appointmentSeed.DoctorEmail];
            var patient = patientsByEmail[appointmentSeed.PatientEmail];
            var appointmentDateTime = today.AddDays(appointmentSeed.DaysFromToday).Add(appointmentSeed.TimeOfDay);

            if (existingAppointments.Any(appointment =>
                    appointment.DoctorId == doctor.Id &&
                    appointment.PatientId == patient.Id &&
                    appointment.Notes == appointmentSeed.Notes))
            {
                continue;
            }

            if (existingAppointments.Any(appointment =>
                    appointment.DoctorId == doctor.Id &&
                    appointment.AppointmentDateTime == appointmentDateTime))
            {
                continue;
            }

            var appointment = new Appointment
            {
                DoctorId = doctor.Id,
                PatientId = patient.Id,
                AppointmentDateTime = appointmentDateTime,
                Status = appointmentSeed.Status,
                Notes = appointmentSeed.Notes
            };
            dbContext.Appointments.Add(appointment);
            existingAppointments.Add(appointment);
        }

        await dbContext.SaveChangesAsync();

        var doctorIds = doctors.Select(doctor => doctor.Id).ToHashSet();
        var seededPatientIds = patientsByEmail.Values.Select(patient => patient.Id).ToHashSet();
        var records = await dbContext.MedicalRecords
            .Where(record => seededPatientIds.Contains(record.PatientId))
            .ToListAsync();

        foreach (var recordSeed in MedicalRecords)
        {
            var patient = patientsByEmail[recordSeed.PatientEmail];
            if (records.Any(record => record.PatientId == patient.Id &&
                                      record.FilePath == "sample-record.pdf"))
            {
                continue;
            }

            var doctor = doctorsByEmail[recordSeed.DoctorEmail];
            var hasCompletedVisit = existingAppointments.Any(appointment =>
                appointment.PatientId == patient.Id &&
                appointment.DoctorId == doctor.Id &&
                appointment.Status == AppointmentStatus.Completed);
            if (!hasCompletedVisit || !doctorIds.Contains(doctor.Id))
                continue;

            var record = new MediCare.Data.Entities.MedicalRecord
            {
                PatientId = patient.Id,
                DoctorId = doctor.Id,
                FileName = "sample-record.pdf",
                FilePath = "sample-record.pdf",
                Description = recordSeed.Description,
                UploadedAt = DateTime.Now.AddDays(-1)
            };
            dbContext.MedicalRecords.Add(record);
            records.Add(record);
        }

        await dbContext.SaveChangesAsync();
    }

    private sealed record UserSeed(
        string FirstName,
        string LastName,
        string Email,
        string Password,
        string NationalId);

    private sealed record DoctorSeed(
        UserSeed User,
        string Specialization,
        decimal ConsultationFee,
        string AvailableDays,
        TimeSpan StartTime,
        TimeSpan EndTime);

    private sealed record PatientSeed(UserSeed User, DateTime DateOfBirth, string MedicalHistory, string Allergies);

    private sealed record AppointmentSeed(
        string DoctorEmail,
        string PatientEmail,
        int DaysFromToday,
        TimeSpan TimeOfDay,
        AppointmentStatus Status,
        string Notes);

    private sealed record MedicalRecordSeed(
        string PatientEmail,
        string DoctorEmail,
        string Description);
}