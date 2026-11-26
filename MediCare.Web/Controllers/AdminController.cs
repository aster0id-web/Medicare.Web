using MediCare.Services;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    public async Task<IActionResult> Dashboard()
    {
        var dashboard = await _adminService.GetDashboardAsync();
        ViewBag.TotalDoctors = dashboard.TotalDoctors;
        ViewBag.TotalPatients = dashboard.TotalPatients;
        ViewBag.TotalAppointments = dashboard.TotalAppointments;
        return View(dashboard);
    }

    [HttpGet]
    public async Task<IActionResult> ExportAppointmentsCsv()
    {
        var appointments = await _adminService.GetAppointmentsForExportAsync();
        var csv = new System.Text.StringBuilder();
        csv.AppendLine("AppointmentId,Patient,Doctor,Department,DateTime,Status,PaymentMethod,PaymentStatus,Notes");

        static string EscapeCsv(string? value)
        {
            var escaped = (value ?? string.Empty).Replace("\"", "\"\"");
            return $"\"{escaped}\"";
        }

        foreach (var appointment in appointments)
        {
            csv.Append(appointment.Id).Append(',')
                .Append(EscapeCsv($"{appointment.Patient?.FirstName} {appointment.Patient?.LastName}".Trim())).Append(',')
                .Append(EscapeCsv($"{appointment.Doctor?.FirstName} {appointment.Doctor?.LastName}".Trim())).Append(',')
                .Append(EscapeCsv(appointment.Doctor?.Specialization?.Name)).Append(',')
                .Append(EscapeCsv(appointment.AppointmentDateTime.ToString("O"))).Append(',')
                .Append(EscapeCsv(appointment.Status.ToString())).Append(',')
                .Append(EscapeCsv(appointment.PaymentMethod)).Append(',')
                .Append(EscapeCsv(appointment.PaymentStatus)).Append(',')
                .AppendLine(EscapeCsv(appointment.Notes));
        }

        return File(
            System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),
            "text/csv",
            $"medicare-appointments-{DateTime.Now:yyyyMMdd}.csv");
    }

    [HttpGet]
    public async Task<IActionResult> EditAppointment(int id)
    {
        var data = await _adminService.GetAppointmentForEditAsync(id);
        if (data == null)
            return NotFound();

        var model = new EditAdminAppointmentViewModel
        {
            Id = data.Appointment.Id,
            DoctorId = data.Appointment.DoctorId,
            AppointmentDateTime = data.Appointment.AppointmentDateTime,
            Status = data.Appointment.Status,
            Notes = data.Appointment.Notes,
            PatientName = $"{data.Appointment.Patient?.FirstName} {data.Appointment.Patient?.LastName}",
            DoctorOptions = data.Doctors
                .Select(doctor => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = doctor.Id.ToString(),
                    Text = $"Dr. {doctor.FirstName} {doctor.LastName}",
                    Selected = doctor.Id == data.Appointment.DoctorId
                })
                .ToList()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAppointment(EditAdminAppointmentViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var data = await _adminService.GetAppointmentForEditAsync(model.Id);
            if (data == null)
                return NotFound();

            model.PatientName = $"{data.Appointment.Patient?.FirstName} {data.Appointment.Patient?.LastName}";
            model.DoctorOptions = data.Doctors
                .Select(doctor => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = doctor.Id.ToString(),
                    Text = $"Dr. {doctor.FirstName} {doctor.LastName}",
                    Selected = doctor.Id == model.DoctorId
                })
                .ToList();
            return View(model);
        }

        var result = await _adminService.UpdateAppointmentAsync(new AdminAppointmentUpdateRequest(
            model.Id,
            model.DoctorId,
            model.AppointmentDateTime,
            model.Status,
            model.Notes));

        if (result.Code == AdminAppointmentResultCode.AppointmentNotFound)
            return NotFound();

        if (result.Code != AdminAppointmentResultCode.Success)
        {
            ModelState.AddModelError(string.Empty, result.Code switch
            {
                AdminAppointmentResultCode.Conflict => "The doctor or patient already has an appointment at that time.",
                AdminAppointmentResultCode.DoctorNotFound => "Select a valid doctor.",
                AdminAppointmentResultCode.InvalidStatus => "Select a valid appointment status.",
                _ => "The appointment could not be updated."
            });

            var data = await _adminService.GetAppointmentForEditAsync(model.Id);
            if (data == null)
                return NotFound();

            model.PatientName = $"{data.Appointment.Patient?.FirstName} {data.Appointment.Patient?.LastName}";
            model.DoctorOptions = data.Doctors
                .Select(doctor => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = doctor.Id.ToString(),
                    Text = $"Dr. {doctor.FirstName} {doctor.LastName}",
                    Selected = doctor.Id == model.DoctorId
                })
                .ToList();
            return View(model);
        }

        TempData["AdminMessage"] = "Appointment updated.";
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAppointment(int id)
    {
        var result = await _adminService.DeleteAppointmentAsync(id);
        if (result.Code == AdminAppointmentResultCode.AppointmentNotFound)
            return NotFound();

        TempData["AdminMessage"] = "Appointment deleted.";
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAppointmentStatus(int id, MediCare.Data.Entities.AppointmentStatus status)
    {
        var result = await _adminService.UpdateAppointmentStatusAsync(id, status);
        if (result.Code == AdminAppointmentResultCode.AppointmentNotFound)
            return NotFound();

        TempData[result.Code == AdminAppointmentResultCode.Success ? "AdminMessage" : "AdminError"] =
            result.Code == AdminAppointmentResultCode.Success
                ? $"Appointment marked as {status}."
                : "Only scheduled appointments can be completed or cancelled.";

        return RedirectToAction(nameof(Dashboard));
    }

    // 1. Loads the Specializations Page
    [HttpGet]
    public async Task<IActionResult> Specializations()
    {
        return View(await _adminService.GetSpecializationsAsync());
    }

    // 2. Saves a New Specialization to the Database
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSpecialization(string specializationName)
    {
        await _adminService.AddSpecializationAsync(specializationName);
        return RedirectToAction("Specializations");
    }

    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var users = await _adminService.GetUsersAsync();
        var model = new AdminUsersViewModel
        {
            Doctors = users.Doctors
                .Select(doctor => new AdminUserListItemViewModel
                {
                    UserId = doctor.UserId,
                    ProfileId = doctor.ProfileId,
                    FullName = doctor.FullName,
                    Email = doctor.Email,
                    Role = doctor.Role,
                    Specialization = doctor.Specialization
                })
                .ToList(),
            Patients = users.Patients
                .Select(patient => new AdminUserListItemViewModel
                {
                    UserId = patient.UserId,
                    ProfileId = patient.ProfileId,
                    FullName = patient.FullName,
                    Email = patient.Email,
                    Role = patient.Role
                })
                .ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> EditUser(string userId)
    {
        var user = await _adminService.GetUserForEditAsync(userId);
        if (user == null)
            return NotFound();

        var model = new EditAdminUserViewModel
        {
            UserId = user.UserId,
            Email = user.Email,
            Role = user.Role,
            NationalId = user.NationalId,
            FirstName = user.FirstName,
            LastName = user.LastName,
            SpecializationId = user.SpecializationId,
            DateOfBirth = user.DateOfBirth,
            ConsultationFee = user.ConsultationFee,
            StartTime = user.StartTime,
            EndTime = user.EndTime,
            AvailableDays = user.AvailableDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        };

        await LoadSpecializationsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(EditAdminUserViewModel model)
    {
        var currentUser = await _adminService.GetUserForEditAsync(model.UserId);
        if (currentUser == null)
            return NotFound();

        model.Email = currentUser.Email;
        model.Role = currentUser.Role;

        if (!ModelState.IsValid)
        {
            await LoadSpecializationsAsync(model);
            return View(model);
        }

        var result = await _adminService.UpdateUserAsync(new AdminUserUpdateRequest(
            model.UserId,
            model.FirstName,
            model.LastName,
            model.NationalId,
            model.SpecializationId,
            model.DateOfBirth,
            model.ConsultationFee,
            model.StartTime,
            model.EndTime,
            model.AvailableDays));

        if (result.Code == AdminServiceResultCode.UserNotFound)
            return NotFound();

        var errorMessage = result.Code switch
        {
            AdminServiceResultCode.InvalidNationalId => "National ID must be exactly 14 digits.",
            AdminServiceResultCode.NationalIdInUse => "This National ID is already registered to another user.",
            AdminServiceResultCode.InvalidSpecialization => "Select a valid specialization.",
            AdminServiceResultCode.InvalidDoctorSchedule => "Enter a valid fee, working hours, and at least one available day.",
            AdminServiceResultCode.DateOfBirthRequired => "Date of birth is required.",
            _ => null
        };

        if (errorMessage != null)
        {
            var fieldName = result.Code switch
            {
                AdminServiceResultCode.InvalidNationalId or AdminServiceResultCode.NationalIdInUse => nameof(model.NationalId),
                AdminServiceResultCode.InvalidSpecialization => nameof(model.SpecializationId),
                AdminServiceResultCode.InvalidDoctorSchedule => nameof(model.AvailableDays),
                AdminServiceResultCode.DateOfBirthRequired => nameof(model.DateOfBirth),
                _ => string.Empty
            };
            ModelState.AddModelError(fieldName, errorMessage);
            await LoadSpecializationsAsync(model);
            return View(model);
        }

        TempData["AdminMessage"] = "User details were updated.";
        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        var user = await _adminService.GetUserForDeleteAsync(userId);
        if (user == null)
            return NotFound();

        return View(new DeleteAdminUserViewModel
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(DeleteAdminUserViewModel model)
    {
        var result = await _adminService.DeleteUserAsync(model.UserId);
        if (result.Code == AdminServiceResultCode.UserNotFound)
            return NotFound();

        if (result.Code == AdminServiceResultCode.LinkedRecords)
        {
            TempData["AdminError"] = "This account cannot be deleted because it has appointments or medical records. Remove or reassign those records first.";
            return RedirectToAction(nameof(Users));
        }

        if (result.Code == AdminServiceResultCode.DeleteFailed)
        {
            TempData["AdminMessage"] = "The account could not be deleted.";
            return RedirectToAction(nameof(Users));
        }

        TempData["AdminMessage"] = "User account deleted.";
        return RedirectToAction(nameof(Users));
    }

    private async Task LoadSpecializationsAsync(EditAdminUserViewModel model)
    {
        var specializations = await _adminService.GetSpecializationsAsync();
        model.SpecializationOptions = specializations
            .Select(s => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Name
            })
            .ToList();
    }
}
