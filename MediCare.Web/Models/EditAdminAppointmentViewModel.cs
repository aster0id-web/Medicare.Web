using System.ComponentModel.DataAnnotations;
using MediCare.Data.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Models;

public sealed class EditAdminAppointmentViewModel
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Doctor")]
    public int DoctorId { get; set; }

    [Required]
    [Display(Name = "Appointment date and time")]
    public DateTime AppointmentDateTime { get; set; }

    [Required]
    public AppointmentStatus Status { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public IList<SelectListItem> DoctorOptions { get; set; } = new List<SelectListItem>();
}
