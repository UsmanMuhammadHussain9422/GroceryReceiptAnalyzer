using System.ComponentModel.DataAnnotations;

namespace GroceryReceiptAnalyzer.Models.Entities
{
    public class PriceHistory
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string ItemName { get; set; } = string.Empty;

        [Required]
        public int StoreId { get; set; }
        public Store Store { get; set; } = null!;

        [Required]
        public decimal Price { get; set; }

        [Required]
        public DateTime Date { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}