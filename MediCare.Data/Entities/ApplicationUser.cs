using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities
{
    public class ApplicationUser : IdentityUser
    {
        public string NationalId { get; set; } = string.Empty;
    }
}