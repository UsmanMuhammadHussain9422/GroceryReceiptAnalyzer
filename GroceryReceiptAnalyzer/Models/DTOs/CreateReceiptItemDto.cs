namespace GroceryReceiptAnalyzer.Models.DTOs
{
    public class CreateReceiptItemDto
    {
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = "Other";
        public decimal Price { get; set; }
        public int Quantity { get; set; } = 1;
    }
}
