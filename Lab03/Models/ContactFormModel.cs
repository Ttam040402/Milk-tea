using System.ComponentModel.DataAnnotations;
using Lab03.Data;
namespace Lab03.Models
{
    public class ContactFormModel
    {
        [Key]
        [Required]
        public int Id { get; set; }
        public string Name { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Message { get; set; }
    }
}
