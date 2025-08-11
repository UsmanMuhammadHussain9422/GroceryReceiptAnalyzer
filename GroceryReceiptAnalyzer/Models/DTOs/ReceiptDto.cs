namespace GroceryReceiptAnalyzer.Models.DTOs
{
    public class ReceiptDto
    {
        public int Id { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public decimal Total { get; set; }
        public string? ImagePath { get; set; }
        public List<ReceiptItemDto> Items { get; set; } = new();
    }
}
