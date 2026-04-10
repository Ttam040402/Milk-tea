using System.ComponentModel.DataAnnotations;

namespace Lab03.Models
{
    public class ProductSize
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        [Required]
        public string Size { get; set; } // "S", "M", "L", v.v.

        [Required]
        [Range(0, 1000000)]
        public decimal Price { get; set; }

        public Product? Product { get; set; }
    }
}
