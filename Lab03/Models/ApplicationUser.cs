using Microsoft.AspNetCore.Identity;
using Microsoft.Build.Framework;

namespace Lab03.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        public string Fullname { get; set; }
        public string? Address { get; set; }
        public string? Age { get; set; }
    }
}
