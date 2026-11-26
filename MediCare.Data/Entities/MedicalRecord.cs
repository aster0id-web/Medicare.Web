using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.Data.Entities
{
    public class MedicalRecord
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PatientId { get; set; }

        [Required]
        public int DoctorId { get; set; }

        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = null!;

        [Required]
        [MaxLength(1024)]
        public string FilePath { get; set; } = null!; // Relative path for serving

        [MaxLength(500)]
        public string? Description { get; set; }

        public DateTime UploadedAt { get; set; }
    }
}

