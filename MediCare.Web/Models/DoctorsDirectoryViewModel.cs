using MediCare.Data.Entities;

namespace MediCare.Web.Models;

public class DoctorsDirectoryViewModel
{
    public IReadOnlyList<Doctor> Doctors { get; set; } = [];
    public IReadOnlyList<MedicalSpecialization> Specializations { get; set; } = [];
    public string? Search { get; set; }
    public int? SelectedSpecializationId { get; set; }
}
