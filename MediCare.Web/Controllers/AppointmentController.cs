using MediCare.Data.Entities;
using MediCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MediCare.Web.Hubs;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace MediCare.Web.Controllers
{
    [Authorize]
    public class AppointmentController : Controller
    {
        private readonly IAppointmentService _appointmentService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly ILogger<AppointmentController> _logger;

        public AppointmentController(IAppointmentService appointmentService,
                                     UserManager<ApplicationUser> userManager,
                                     IHubContext<NotificationHub> hubContext,
                                     ILogger<AppointmentController> logger)
        {
            _appointmentService = appointmentService;
            _userManager = userManager;
            _hubContext = hubContext;
            _logger = logger;
        }

        [Authorize(Roles = "Patient")]
        [HttpGet]
        public async Task<IActionResult> Book(int? doctorId, int? specializationId)
        {
            ViewBag.DoctorId = doctorId;
            ViewBag.SpecializationId = specializationId;
            ViewBag.Specializations = await _appointmentService.GetSpecializationsAsync();
            return View();
        }

        [Authorize(Roles = "Patient")]
        [HttpGet]
        public async Task<JsonResult> GetDoctorsBySpecialization(int specializationId)
        {
            var doctors = await _appointmentService.GetDoctorsBySpecializationAsync(specializationId);

            return Json(doctors.Select(doctor => new
            {
                id = doctor.Id,
                fullName = doctor.FullName,
                consultationFee = doctor.ConsultationFee,
                feeDisplay = $"Dr. {doctor.FullName} — {doctor.ConsultationFee:N0} EGP"
            }));
        }

        [Authorize(Roles = "Patient")]
        [HttpGet]
        public async Task<JsonResult> GetAvailableSlots(int doctorId, DateTime date)
        {
            var slots = await _appointmentService.GetAvailableSlotsAsync(doctorId, date);
            return Json(new { slots = slots.Slots, message = slots.Message });
        }

        [Authorize(Roles = "Patient")]
        [HttpGet]
        public async Task<IActionResult> Reschedule(int id)
        {
            var patientUserId = _userManager.GetUserId(User);
            if (patientUserId == null)
                return Challenge();

            var appointment = await _appointmentService.GetAppointmentForRescheduleAsync(id, patientUserId);
            if (appointment == null)
                return NotFound();

            return View(appointment);
        }

        [Authorize(Roles = "Patient")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(int id, DateTime newDateTime)
        {
            var patientUserId = _userManager.GetUserId(User);
            if (patientUserId == null)
                return Challenge();

            var appointment = await _appointmentService.GetAppointmentForRescheduleAsync(id, patientUserId);
            if (appointment == null)
                return NotFound();

            var result = await _appointmentService.RescheduleAppointmentAsync(id, patientUserId, newDateTime);
            if (result.Code == AppointmentOperationCode.AppointmentNotFound)
                return NotFound();

            if (result.Code != AppointmentOperationCode.Success)
            {
                ModelState.AddModelError(string.Empty, result.Code switch
                {
                    AppointmentOperationCode.InvalidAppointmentDateTime => "Choose a future date and time.",
                    AppointmentOperationCode.Conflict => "That time is no longer available. Please choose another slot.",
                    AppointmentOperationCode.InvalidStatus => "Only scheduled appointments can be rescheduled.",
                    _ => "The appointment could not be rescheduled."
                });
                return View(appointment);
            }

            await TrySendNotificationAsync(result.DoctorUserId!,
                "ReceiveNotification",
                "Appointment Rescheduled",
                $"{result.ActorFullName} rescheduled an appointment to {result.AppointmentDateTime}.",
                "primary");

            TempData["SuccessMessage"] = "Appointment rescheduled successfully.";
            return RedirectToAction("Patient", "Dashboard");
        }

        [Authorize(Roles = "Patient")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(
            int doctorId,
            DateTime appointmentDateTime,
            string? notes,
            string? paymentMethod)
        {
            var patientUserId = _userManager.GetUserId(User);
            if (patientUserId == null)
                return Challenge();

            var result = await _appointmentService.BookAppointmentAsync(
                patientUserId,
                doctorId,
                appointmentDateTime,
                notes,
                paymentMethod);

            if (result.Code == AppointmentOperationCode.PastDate)
            {
                TempData["ErrorMessage"] = "Appointments cannot be booked in the past.";
                return RedirectToAction("Book", new { doctorId });
            }

            if (result.Code == AppointmentOperationCode.PatientNotFound)
                return NotFound("Patient profile not found.");

            if (result.Code == AppointmentOperationCode.DoctorNotFound)
                return NotFound("Doctor profile not found.");

            if (result.Code == AppointmentOperationCode.Conflict)
            {
                ModelState.AddModelError(string.Empty,
                    "The selected time slot is no longer available. Please choose another.");

                ViewBag.DoctorId = doctorId;
                ViewBag.Specializations = await _appointmentService.GetSpecializationsAsync();
                return View();
            }

            if (result.Code != AppointmentOperationCode.Success)
            {
                ModelState.AddModelError(string.Empty, "The appointment could not be booked.");
                ViewBag.DoctorId = doctorId;
                ViewBag.Specializations = await _appointmentService.GetSpecializationsAsync();
                return View();
            }

            if (!string.IsNullOrEmpty(result.DoctorUserId))
            {
                await TrySendNotificationAsync(result.DoctorUserId,
                    "ReceiveNotification",
                    "New Appointment Booked",
                    $"{result.ActorFullName} booked an appointment for {result.AppointmentDateTime}.",
                    "primary");
            }

            return RedirectToAction("Patient", "Dashboard");
        }

        [Authorize(Roles = "Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status)
        {
            var doctorUserId = _userManager.GetUserId(User);
            if (doctorUserId == null)
                return Challenge();

            var result = await _appointmentService.UpdateAppointmentStatusAsync(doctorUserId, id, status);
            if (result.Code is AppointmentOperationCode.DoctorNotFound or AppointmentOperationCode.AppointmentNotFound)
                return NotFound();

            if (result.Code != AppointmentOperationCode.Success)
            {
                TempData["ErrorMessage"] = "Only scheduled appointments can be completed or cancelled.";
                return RedirectToAction("Doctor", "Dashboard");
            }

            if (!string.IsNullOrEmpty(result.PatientUserId))
            {
                await TrySendNotificationAsync(result.PatientUserId,
                    "ReceiveNotification",
                    "Appointment Status Updated",
                    $"Dr. {result.ActorFullName} marked your appointment as {result.Status} for {result.AppointmentDateTime}.",
                    result.Status == AppointmentStatus.Completed ? "success" : "warning");
            }

            TempData["SuccessMessage"] = $"Appointment marked as {result.Status}.";
            return RedirectToAction("Doctor", "Dashboard");
        }

        [Authorize(Roles = "Patient")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var patientUserId = _userManager.GetUserId(User);
            if (patientUserId == null)
                return Challenge();

            var result = await _appointmentService.CancelAppointmentAsync(patientUserId, id);
            if (result.Code is AppointmentOperationCode.PatientNotFound or AppointmentOperationCode.AppointmentNotFound)
                return NotFound();

            if (result.Code != AppointmentOperationCode.Success)
            {
                TempData["ErrorMessage"] = "Only scheduled appointments can be cancelled.";
                return RedirectToAction("Patient", "Dashboard");
            }

            if (!string.IsNullOrEmpty(result.DoctorUserId))
            {
                await TrySendNotificationAsync(result.DoctorUserId,
                    "ReceiveNotification",
                    "Appointment Cancelled",
                    $"{result.ActorFullName} cancelled an appointment for {result.AppointmentDateTime}.",
                    "warning");
            }

            TempData["SuccessMessage"] = "Appointment cancelled successfully.";
            return RedirectToAction("Patient", "Dashboard");
        }

        private async Task TrySendNotificationAsync(string userId, string eventName, params object?[] arguments)
        {
            try
            {
                await _hubContext.Clients.User(userId).SendCoreAsync(eventName, arguments);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "SignalR notification {EventName} failed for user {UserId}.", eventName, userId);
            }
        }
    }
}