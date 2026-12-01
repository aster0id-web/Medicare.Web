using MediCare.Services;
using MediCare.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly IDashboardService _dashboardService;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(
            IDashboardService dashboardService,
            UserManager<ApplicationUser> userManager)
        {
            _dashboardService = dashboardService;
            _userManager = userManager;
        }

        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Patient()
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
                return NotFound("Patient profile not found.");

            var dashboard = await _dashboardService.GetPatientDashboardAsync(userId);
            if (dashboard == null)
                return NotFound("Patient profile not found.");

            return View(new PatientDashboardViewModel
            {
                Records = dashboard.Records
                    .Select(record => new PatientRecordViewModel
                    {
                        Id = record.Id,
                        FileName = record.FileName,
                        FilePath = record.FilePath,
                        Description = record.Description,
                        UploadedAt = record.UploadedAt,
                        DoctorName = record.DoctorName
                    })
                    .ToList(),
                Appointments = dashboard.Appointments.ToList(),
                MedicalHistory = dashboard.MedicalHistory,
                Allergies = dashboard.Allergies
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> UpdateMedicalProfile(string? medicalHistory, string? allergies)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
                return NotFound("Patient profile not found.");

            var updated = await _dashboardService.UpdatePatientMedicalProfileAsync(userId, medicalHistory, allergies);
            if (!updated)
                return NotFound("Patient profile not found.");

            TempData["SuccessMessage"] = "Your medical history and allergies were updated.";
            return RedirectToAction(nameof(Patient));
        }

        [HttpGet]
        public async Task<IActionResult> PrintSlip(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
                return NotFound();

            var privileged = User.IsInRole("Admin") || User.IsInRole("Doctor");
            var confirmation = await _dashboardService.GetAppointmentConfirmationAsync(id, userId, privileged);
            if (confirmation == null)
                return NotFound();

            return View("PrintSlip", confirmation);
        }

        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Doctor()
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
                return NotFound();

            var dashboard = await _dashboardService.GetDoctorDashboardAsync(userId);
            if (dashboard == null)
                return NotFound();

            ViewBag.TotalAppointments = dashboard.TotalAppointments;
            ViewBag.ScheduledAppointments = dashboard.ScheduledAppointments;
            ViewBag.CompletedAppointments = dashboard.CompletedAppointments;
            ViewBag.DoctorSchedule = dashboard;
            return View(dashboard.Appointments);
        }

        [Authorize(Roles = "Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSchedule(decimal consultationFee, TimeSpan startTime, TimeSpan endTime, string[]? availableDays)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
                return NotFound();

            var result = await _dashboardService.UpdateDoctorScheduleAsync(userId,
                new DoctorScheduleUpdateRequest(consultationFee, startTime, endTime, availableDays ?? []));
            TempData[result == DoctorScheduleUpdateCode.Success ? "SuccessMessage" : "ErrorMessage"] =
                result == DoctorScheduleUpdateCode.Success
                    ? "Your schedule and consultation fee were updated."
                    : "Enter a valid fee (100–5000 EGP), working hours, and at least one available day.";
            return RedirectToAction(nameof(Doctor));
        }

        [Authorize(Roles = "Doctor,Admin")]
        [HttpGet]
        public async Task<IActionResult> PatientHistory(int patientId)
        {
            if (patientId <= 0)
                return NotFound();

            var history = await _dashboardService.GetPatientClinicalHistoryAsync(patientId);
            if (history == null)
                return NotFound();

            return View(history);
        }

        [Authorize(Roles = "Doctor")]
        [HttpGet]
        public async Task<IActionResult> GetDoctorCalendarEvents()
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
                return NotFound();

            var events = await _dashboardService.GetDoctorCalendarEventsAsync(userId);
            if (events == null)
                return NotFound();

            return Json(events.Select(calendarEvent => new
            {
                id = calendarEvent.Id,
                title = calendarEvent.Title,
                start = calendarEvent.Start,
                end = calendarEvent.End,
                color = calendarEvent.Color,
                extendedProps = new
                {
                    status = calendarEvent.Status.ToString(),
                    notes = calendarEvent.Notes
                }
            }));
        }
    }

    // ViewModel for patient medical records
    public class PatientRecordViewModel
    {
        public int Id { get; set; }
        public string FileName { get; set; } = null!;
        public string FilePath { get; set; } = null!;
        public string? Description { get; set; }
        public DateTime UploadedAt { get; set; }
        public string? DoctorName { get; set; }
    }

    public class PatientDashboardViewModel
    {
        public IList<PatientRecordViewModel> Records { get; set; } = new List<PatientRecordViewModel>();
        public IList<Appointment> Appointments { get; set; } = new List<Appointment>();
        public string? MedicalHistory { get; set; }
        public string? Allergies { get; set; }
    }
}
