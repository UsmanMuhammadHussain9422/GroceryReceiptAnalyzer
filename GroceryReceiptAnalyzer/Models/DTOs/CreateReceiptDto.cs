namespace GroceryReceiptAnalyzer.Models.DTOs
{
    public class CreateReceiptDto
    {
        public string StoreName { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public decimal Total { get; set; }
        public List<CreateReceiptItemDto> Items { get; set; } = [];
    }
}
