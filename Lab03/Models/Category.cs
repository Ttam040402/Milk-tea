using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lab03.Models
{
    
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string Name { get; set; }

        public List<Product>? Products { get; set; }
        public List<Equipment>? Equipments { get; set; }

        public bool IsForUserMenu { get; set; } = true;
    }
}
