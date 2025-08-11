using System.ComponentModel.DataAnnotations;

namespace GroceryReceiptAnalyzer.Models.Entities
{
    public class ReceiptItem
    {
        public int Id { get; set; }

        [Required]
        public int ReceiptId { get; set; }
        public Receipt Receipt { get; set; } = null!;

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Category { get; set; } = "Other";

        [Required]
        public decimal Price { get; set; }

        [Required]
        public int Quantity { get; set; } = 1;

        public decimal TotalPrice => Price * Quantity;
    }
}