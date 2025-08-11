using System.ComponentModel.DataAnnotations;

namespace GroceryReceiptAnalyzer.Models.Entities
{
    public class Store
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Address { get; set; }

        [MaxLength(20)]
        public string? Phone { get; set; }

        public ICollection<Receipt> Receipts { get; set; } = new List<Receipt>();
        public ICollection<PriceHistory> PriceHistories { get; set; } = new List<PriceHistory>();
    }
}