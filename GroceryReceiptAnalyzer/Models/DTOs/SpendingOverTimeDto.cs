namespace GroceryReceiptAnalyzer.Models.DTOs
{
    public class SpendingOverTimeDto
    {
        public DateTime Date { get; set; }
        public decimal Total { get; set; }
        public string Store { get; set; } = string.Empty;
    }
}