namespace GroceryReceiptAnalyzer.Models.DTOs
{
    public class PriceTrackingDto
    {
        public string ItemName { get; set; } = string.Empty;
        public List<PricePointDto> Prices { get; set; } = new();
    }
}