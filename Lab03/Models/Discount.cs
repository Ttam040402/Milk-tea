using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Lab03.Models
{
    public class Discount
    {
        public int Id { get; set; }
        [Required]
        [StringLength(20)]
        public string Code { get; set; }
        [Required]
        [StringLength(100)]
        public string Name { get; set; }
        [StringLength(500)]
        public string Description { get; set; }
        public DiscountType Type { get; set; }
        [Range(0, 1000000)]
        public decimal Value { get; set; }
        [Range(0, double.MaxValue)]
        public decimal MinimumOrderValue { get; set; }
        [Range(0, double.MaxValue)]
        public decimal MaximumDiscountAmount { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; }
        public int UsageLimit { get; set; }
        public int UsageCount { get; set; }

        // THÊM MỚI
        public bool IsHidden { get; set; } = false;
    }
    public enum DiscountType
    {
        Percentage,
        FixedAmount
    }
}
