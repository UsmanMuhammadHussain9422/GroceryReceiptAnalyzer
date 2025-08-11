namespace GroceryReceiptAnalyzer.Models.DTOs
{
    public class AnalyticsDto
    {
        public decimal TotalSpent { get; set; }
        public int TotalReceipts { get; set; }
        public decimal AveragePerTrip { get; set; }
        public string TopCategory { get; set; } = string.Empty;
        public List<CategorySpendingDto> CategorySpending { get; set; } = new();
        public List<SpendingOverTimeDto> SpendingOverTime { get; set; } = new();
        public List<PriceChangeDto> PriceChanges { get; set; } = new();
    }
}