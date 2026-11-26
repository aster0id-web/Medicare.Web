using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Models;

public class AdminUsersViewModel
{
    public IList<AdminUserListItemViewModel> Doctors { get; set; } = new List<AdminUserListItemViewModel>();
    public IList<AdminUserListItemViewModel> Patients { get; set; } = new List<AdminUserListItemViewModel>();
}

public class AdminUserListItemViewModel
{
    public string UserId { get; set; } = string.Empty;
    public int ProfileId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? Specialization { get; set; }
}

public class EditAdminUserViewModel
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [StringLength(14, MinimumLength = 14, ErrorMessage = "National ID must be exactly 14 characters.")]
    [Display(Name = "National ID")]
    public string NationalId { get; set; } = string.Empty;

    [Display(Name = "Specialization")]
    public int? SpecializationId { get; set; }

    [Display(Name = "Date of birth")]
    [DataType(DataType.Date)]
    public System.DateTime? DateOfBirth { get; set; }

    [Range(100, 5000)]
    [Display(Name = "Consultation Fee (EGP)")]
    public decimal ConsultationFee { get; set; } = 400;

    [Display(Name = "Start Time")]
    public TimeSpan StartTime { get; set; } = new(9, 0, 0);

    [Display(Name = "End Time")]
    public TimeSpan EndTime { get; set; } = new(17, 0, 0);

    public string[] AvailableDays { get; set; } = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday"];

    public IList<SelectListItem> SpecializationOptions { get; set; } = new List<SelectListItem>();
}

public class DeleteAdminUserViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
