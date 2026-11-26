using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using MediCare.Services;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticFiles;

namespace MediCare.Web.Controllers;

[Authorize]
public class MedicalRecordsController : Controller
{
    private readonly IMedicalRecordService _medicalRecordService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public MedicalRecordsController(
        IMedicalRecordService medicalRecordService,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env)
    {
        _medicalRecordService = medicalRecordService;
        _userManager = userManager;
        _env = env;
    }

    [HttpGet]
    [Authorize(Roles = "Doctor,Admin")]
    public async Task<IActionResult> Upload()
    {
        await LoadUploadPatientsAsync();
        return View();
    }

    [HttpPost]
    [Authorize(Roles = "Doctor,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile file, string? description, string nationalId)
    {
        if (file == null || file.Length == 0)
        {
            ModelState.AddModelError("file", "Please select a file to upload.");
            await LoadUploadPatientsAsync();
            return View();
        }

        var extension = Path.GetExtension(file.FileName);
        var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
        if (!allowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("file", "Only PDF, JPG, JPEG, and PNG files are allowed.");
            await LoadUploadPatientsAsync();
            return View();
        }

        const long maxFileSize = 5 * 1024 * 1024;
        if (file.Length > maxFileSize)
        {
            ModelState.AddModelError("file", "The file size must not exceed 5 MB.");
            await LoadUploadPatientsAsync();
            return View();
        }

        var doctorUserId = _userManager.GetUserId(User);
        if (doctorUserId == null)
        {
            ModelState.AddModelError(string.Empty, "No Doctor profile found for your account.");
            await LoadUploadPatientsAsync();
            return View();
        }

        var target = await _medicalRecordService.GetUploadTargetAsync(nationalId, doctorUserId);
        if (target.Status == MedicalRecordUploadStatus.PatientNotFound)
        {
            ModelState.AddModelError("nationalId", "Patient with this National ID not found.");
            await LoadUploadPatientsAsync();
            return View();
        }

        if (target.Status == MedicalRecordUploadStatus.PatientProfileNotFound)
        {
            ModelState.AddModelError("nationalId", "Patient record not found for this user.");
            await LoadUploadPatientsAsync();
            return View();
        }

        if (target.Status == MedicalRecordUploadStatus.DoctorNotFound)
        {
            ModelState.AddModelError(string.Empty, "No Doctor profile found for your account.");
            await LoadUploadPatientsAsync();
            return View();
        }

        var uploadRoot = Path.Combine(_env.ContentRootPath, "App_Data", "MedicalRecords");
        Directory.CreateDirectory(uploadRoot);

        var uniqueFileName = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName);
        var filePath = Path.Combine(uploadRoot, uniqueFileName);
        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        await _medicalRecordService.SaveRecordAsync(
            target.PatientId!.Value,
            target.DoctorId!.Value,
            file.FileName,
            uniqueFileName,
            description);

        TempData["SuccessMessage"] = "Medical record uploaded successfully!";
        return RedirectToAction("Upload");
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Download(int id)
    {
        var currentUserId = _userManager.GetUserId(User);
        if (currentUserId == null)
            return NotFound();

        var isDoctorOrAdmin = User.IsInRole("Doctor") || User.IsInRole("Admin");
        var record = await _medicalRecordService.GetAuthorizedRecordAsync(id, currentUserId, isDoctorOrAdmin);
        if (record == null)
            return NotFound();
        if (!record.IsAuthorized)
            return Forbid();

        var privateRoot = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "App_Data", "MedicalRecords"));
        var privatePath = Path.GetFullPath(Path.Combine(privateRoot, Path.GetFileName(record.FilePath ?? string.Empty)));
        var privatePrefix = privateRoot.EndsWith(Path.DirectorySeparatorChar)
            ? privateRoot
            : privateRoot + Path.DirectorySeparatorChar;

        string? resolvedPath = privatePath.StartsWith(privatePrefix, StringComparison.OrdinalIgnoreCase) &&
                               System.IO.File.Exists(privatePath)
            ? privatePath
            : null;

        if (resolvedPath == null &&
            record.FilePath.StartsWith("/uploads/records/", StringComparison.OrdinalIgnoreCase))
        {
            var legacyFileName = Path.GetFileName(record.FilePath);
            if (!string.IsNullOrWhiteSpace(legacyFileName) &&
                string.Equals(legacyFileName, record.FileName, StringComparison.OrdinalIgnoreCase))
            {
                var legacyRoot = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads", "records"));
                var legacyPath = Path.GetFullPath(Path.Combine(legacyRoot, legacyFileName));
                var legacyPrefix = legacyRoot.EndsWith(Path.DirectorySeparatorChar)
                    ? legacyRoot
                    : legacyRoot + Path.DirectorySeparatorChar;
                if (legacyPath.StartsWith(legacyPrefix, StringComparison.OrdinalIgnoreCase) &&
                    System.IO.File.Exists(legacyPath))
                {
                    resolvedPath = legacyPath;
                }
            }
        }

        if (resolvedPath == null)
            return NotFound();

        var contentTypeProvider = new FileExtensionContentTypeProvider();
        if (!contentTypeProvider.TryGetContentType(record.FileName, out var contentType))
            contentType = "application/octet-stream";

        return PhysicalFile(resolvedPath, contentType, Path.GetFileName(record.FileName));
    }

    private async Task LoadUploadPatientsAsync()
    {
        ViewBag.Patients = await _medicalRecordService.GetPatientsForUploadAsync();
    }
}

