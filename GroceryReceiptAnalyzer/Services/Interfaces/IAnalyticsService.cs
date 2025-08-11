using GroceryReceiptAnalyzer.Models.DTOs;

namespace GroceryReceiptAnalyzer.Services.Interfaces
{
    public interface IAnalyticsService
    {
        Task<AnalyticsDto> GetAnalyticsAsync();
        Task<List<CategorySpendingDto>> GetCategorySpendingAsync();
        Task<List<SpendingOverTimeDto>> GetSpendingOverTimeAsync(DateTime? startDate = null, DateTime? endDate = null);
        Task<List<PriceChangeDto>> GetPriceChangesAsync(int days = 30);
        Task<List<PriceTrackingDto>> GetPriceTrackingAsync(string? itemName = null);
    }
}
