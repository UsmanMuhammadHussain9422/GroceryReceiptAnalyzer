
// Models/Entities/Receipt.cs
using System.ComponentModel.DataAnnotations;

namespace GroceryReceiptAnalyzer.Models.Entities
{
    public class Receipt
    {
        public int Id { get; set; }

        [Required]
        public int StoreId { get; set; }
        public Store Store { get; set; } = null!;

        [Required]
        public DateTime Date { get; set; }

        [Required]
        public decimal Total { get; set; }

        public string? ImagePath { get; set; }
        public string? RawOcrText { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<ReceiptItem> Items { get; set; } = new List<ReceiptItem>();
    }
}