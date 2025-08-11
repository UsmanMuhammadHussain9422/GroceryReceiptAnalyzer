namespace GroceryReceiptAnalyzer.Models.DTOs
{
    public class PricePointDto
    {
        public DateTime Date { get; set; }
        public decimal Price { get; set; }
        public string Store { get; set; } = string.Empty;
    }
}