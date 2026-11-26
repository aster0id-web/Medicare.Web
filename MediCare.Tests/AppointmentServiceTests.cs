using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using MediCare.Data.UnitOfWork;
using MediCare.Services;
using Moq;
using Xunit;

namespace MediCare.Tests;

/// <summary>
/// Unit tests for <see cref="AppointmentService"/>.
/// Each test uses Moq to isolate the service from the database.
/// </summary>
public class AppointmentServiceTests
{
    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>Creates a doctor available every day 09:00-17:00.</summary>
    private static Doctor MakeDoctor(int id = 1, string days = "Sunday,Monday,Tuesday,Wednesday,Thursday,Friday,Saturday") =>
        new()
        {
            Id = id,
            UserId = $"doctor-user-{id}",
            FirstName = "Alice",
            LastName = "Smith",
            SpecializationId = 1,
            ConsultationFee = 100m,
            AvailableDays = days,
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(17, 0, 0)
        };

    private static Patient MakePatient(int id = 1) =>
        new()
        {
            Id = id,
            UserId = $"patient-user-{id}",
            FirstName = "Bob",
            LastName = "Jones",
            DateOfBirth = new DateTime(1990, 1, 1)
        };

    /// <summary>
    /// Builds a fully-wired mock <see cref="IUnitOfWork"/> and returns both
    /// the mock and the service under test.
    /// </summary>
    private static (Mock<IUnitOfWork> uow, AppointmentService sut) BuildSut(
        IEnumerable<Doctor>? doctors = null,
        IEnumerable<Patient>? patients = null,
        IEnumerable<Appointment>? appointments = null,
        IEnumerable<MedicalSpecialization>? specializations = null)
    {
        var mockDoctorRepo = new Mock<IGenericRepository<Doctor>>();
        mockDoctorRepo.Setup(r => r.GetAllAsync())
                      .ReturnsAsync((doctors ?? Enumerable.Empty<Doctor>()).ToList());

        var mockPatientRepo = new Mock<IGenericRepository<Patient>>();
        mockPatientRepo.Setup(r => r.GetAllAsync())
                       .ReturnsAsync((patients ?? Enumerable.Empty<Patient>()).ToList());

        var mockAppointmentRepo = new Mock<IGenericRepository<Appointment>>();
        var appointmentList = (appointments ?? Enumerable.Empty<Appointment>()).ToList();
        mockAppointmentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(appointmentList);
        mockAppointmentRepo.Setup(r => r.GetByIdAsync(It.IsAny<int>()))
                           .ReturnsAsync((int id) => appointmentList.FirstOrDefault(a => a.Id == id));
        mockAppointmentRepo.Setup(r => r.AddAsync(It.IsAny<Appointment>())).Returns(Task.CompletedTask);
        mockAppointmentRepo.Setup(r => r.Update(It.IsAny<Appointment>()));

        var mockSpecRepo = new Mock<IGenericRepository<MedicalSpecialization>>();
        mockSpecRepo.Setup(r => r.GetAllAsync())
                    .ReturnsAsync((specializations ?? Enumerable.Empty<MedicalSpecialization>()).ToList());

        var mockUow = new Mock<IUnitOfWork>();
        mockUow.Setup(u => u.Doctors).Returns(mockDoctorRepo.Object);
        mockUow.Setup(u => u.Patients).Returns(mockPatientRepo.Object);
        mockUow.Setup(u => u.Appointments).Returns(mockAppointmentRepo.Object);
        mockUow.Setup(u => u.MedicalSpecializations).Returns(mockSpecRepo.Object);
        mockUow.Setup(u => u.SaveAsync()).ReturnsAsync(1);

        var sut = new AppointmentService(mockUow.Object);
        return (mockUow, sut);
    }

    // -----------------------------------------------------------------------
    // Test 1 – Returns 30-minute slots within doctor's working hours
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GetAvailableSlots_ReturnsThirtyMinuteSlots_WithinDoctorWorkingHours()
    {
        // Arrange – doctor works 09:00-11:00 on a future Monday
        var doctor = MakeDoctor();
        doctor.StartTime = new TimeSpan(9, 0, 0);
        doctor.EndTime = new TimeSpan(11, 0, 0);

        var nextMonday = GetNextWeekday(DayOfWeek.Monday);
        var (_, sut) = BuildSut(doctors: [doctor]);

        // Act
        var result = await sut.GetAvailableSlotsAsync(doctor.Id, nextMonday);

        // Assert – slots should be 09:00, 09:30, 10:00, 10:30 (4 slots)
        Assert.Null(result.Message);
        Assert.Equal(4, result.Slots.Count);
        Assert.Equal(["09:00", "09:30", "10:00", "10:30"], result.Slots);

        // Every consecutive pair should differ by exactly 30 minutes
        for (int i = 1; i < result.Slots.Count; i++)
        {
            var prev = TimeSpan.Parse(result.Slots[i - 1]);
            var curr = TimeSpan.Parse(result.Slots[i]);
            Assert.Equal(TimeSpan.FromMinutes(30), curr - prev);
        }
    }

    // -----------------------------------------------------------------------
    // Test 2 – Returns empty / unavailable message on a doctor's off-day
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GetAvailableSlots_ReturnsEmptyWithMessage_WhenDateIsOffDay()
    {
        // Arrange – doctor only works Monday–Friday; request Saturday
        var doctor = MakeDoctor(days: "Monday,Tuesday,Wednesday,Thursday,Friday");
        var nextSaturday = GetNextWeekday(DayOfWeek.Saturday);
        var (_, sut) = BuildSut(doctors: [doctor]);

        // Act
        var result = await sut.GetAvailableSlotsAsync(doctor.Id, nextSaturday);

        // Assert
        Assert.Empty(result.Slots);
        Assert.NotNull(result.Message);
        Assert.Contains("not available", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    // -----------------------------------------------------------------------
    // Test 3 – Excludes already-booked active slots
    // -----------------------------------------------------------------------

    [Fact]
    public async Task GetAvailableSlots_ExcludesBookedSlots_FromResults()
    {
        // Arrange – doctor works 09:00-10:00; one active booking at 09:00
        var doctor = MakeDoctor();
        doctor.StartTime = new TimeSpan(9, 0, 0);
        doctor.EndTime = new TimeSpan(10, 0, 0);

        var nextMonday = GetNextWeekday(DayOfWeek.Monday);
        var bookedSlot = nextMonday.Date.AddHours(9); // 09:00

        var existingAppointment = new Appointment
        {
            Id = 1,
            DoctorId = doctor.Id,
            PatientId = 99,
            AppointmentDateTime = bookedSlot,
            Status = AppointmentStatus.Scheduled
        };

        var (_, sut) = BuildSut(doctors: [doctor], appointments: [existingAppointment]);

        // Act
        var result = await sut.GetAvailableSlotsAsync(doctor.Id, nextMonday);

        // Assert – only 09:30 remains; 09:00 is booked
        Assert.DoesNotContain("09:00", result.Slots);
        Assert.Contains("09:30", result.Slots);
    }

    // -----------------------------------------------------------------------
    // Test 4 – Rejects booking when doctor already has appointment at that time
    // -----------------------------------------------------------------------

    [Fact]
    public async Task BookAppointment_ReturnsConflict_WhenDoctorAlreadyBookedAtThatTime()
    {
        // Arrange
        var doctor = MakeDoctor();
        var patient = MakePatient();
        var conflictTime = GetNextWeekday(DayOfWeek.Monday).Date.AddHours(10); // 10:00

        var existingAppointment = new Appointment
        {
            Id = 1,
            DoctorId = doctor.Id,
            PatientId = 99, // different patient
            AppointmentDateTime = conflictTime,
            Status = AppointmentStatus.Scheduled
        };

        var (_, sut) = BuildSut(
            doctors: [doctor],
            patients: [patient],
            appointments: [existingAppointment]);

        // Act
        var result = await sut.BookAppointmentAsync(
            patient.UserId,
            doctor.Id,
            conflictTime,
            notes: null,
            paymentMethod: "Offline");

        // Assert
        Assert.Equal(AppointmentOperationCode.Conflict, result.Code);
    }

    // -----------------------------------------------------------------------
    // Test 5 – Rejects booking for a date in the past
    // -----------------------------------------------------------------------

    [Fact]
    public async Task BookAppointment_ReturnsPastDate_WhenAppointmentDateTimeIsInThePast()
    {
        // Arrange – yesterday at 10:00 is always in the past
        var doctor = MakeDoctor();
        var patient = MakePatient();
        var pastDateTime = DateTime.Now.AddDays(-1).Date.AddHours(10);

        var (_, sut) = BuildSut(doctors: [doctor], patients: [patient]);

        // Act
        var result = await sut.BookAppointmentAsync(
            patient.UserId,
            doctor.Id,
            pastDateTime,
            notes: null,
            paymentMethod: "Offline");

        // Assert
        Assert.Equal(AppointmentOperationCode.PastDate, result.Code);
    }

    // -----------------------------------------------------------------------
    // Test 6 – Cancel a scheduled appointment → status becomes Cancelled
    // -----------------------------------------------------------------------

    [Fact]
    public async Task CancelAppointment_ReturnsSuccess_AndAppointmentStatusBecomeCancelled()
    {
        // Arrange
        var doctor = MakeDoctor();
        var patient = MakePatient();
        var appointment = new Appointment
        {
            Id = 42,
            DoctorId = doctor.Id,
            PatientId = patient.Id,
            AppointmentDateTime = GetNextWeekday(DayOfWeek.Wednesday).Date.AddHours(10),
            Status = AppointmentStatus.Scheduled
        };

        var (mockUow, sut) = BuildSut(
            doctors: [doctor],
            patients: [patient],
            appointments: [appointment]);

        // Act
        var result = await sut.CancelAppointmentAsync(patient.UserId, appointment.Id);

        // Assert – operation reports success
        Assert.Equal(AppointmentOperationCode.Success, result.Code);
        Assert.Equal(AppointmentStatus.Cancelled, result.Status);

        // Verify the appointment entity was mutated to Cancelled before Update was called
        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);

        // Verify persistence was attempted
        mockUow.Verify(u => u.Appointments.Update(It.Is<Appointment>(a => a.Id == 42)), Times.Once);
        mockUow.Verify(u => u.SaveAsync(), Times.Once);
    }

    // -----------------------------------------------------------------------
    // Private helpers
    // -----------------------------------------------------------------------

    /// <summary>Returns the next occurrence of <paramref name="day"/> (always future).</summary>
    private static DateTime GetNextWeekday(DayOfWeek day)
    {
        var date = DateTime.Today.AddDays(1); // start from tomorrow
        while (date.DayOfWeek != day)
            date = date.AddDays(1);
        return date;
    }
}
