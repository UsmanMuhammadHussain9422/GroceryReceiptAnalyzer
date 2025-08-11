namespace GroceryReceiptAnalyzer.Models.DTOs
{
    public class PriceChangeDto
    {
        public string ItemName { get; set; } = string.Empty;
        public decimal PreviousPrice { get; set; }
        public decimal CurrentPrice { get; set; }
        public decimal ChangePercentage { get; set; }
        public string PreviousStore { get; set; } = string.Empty;
        public string CurrentStore { get; set; } = string.Empty;
        public DateTime PreviousDate { get; set; }
        public DateTime CurrentDate { get; set; }
    }
}