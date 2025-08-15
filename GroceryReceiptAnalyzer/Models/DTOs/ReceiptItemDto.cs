namespace GroceryReceiptAnalyzer.Models.DTOs
{
    public class ReceiptItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public long Quantity { get; set; }
        public decimal TotalPrice { get; set; }
    }
}