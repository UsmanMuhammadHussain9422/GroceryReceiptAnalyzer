using Microsoft.EntityFrameworkCore;
using GroceryReceiptAnalyzer.Data;
using GroceryReceiptAnalyzer.Models.DTOs;
using GroceryReceiptAnalyzer.Services.Interfaces;

namespace GroceryReceiptAnalyzer.Services.Implementations
{
    public class AnalyticsService : IAnalyticsService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AnalyticsService> _logger;

        public AnalyticsService(ApplicationDbContext context, ILogger<AnalyticsService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<AnalyticsDto> GetAnalyticsAsync()
        {
            var receipts = await _context.Receipts
                .Include(r => r.Store)
                .Include(r => r.Items)
                .ToListAsync();

            var totalSpent = receipts.Sum(r => r.Total);
            var totalReceipts = receipts.Count;
            var averagePerTrip = totalReceipts > 0 ? totalSpent / totalReceipts : 0;

            var categorySpending = await GetCategorySpendingAsync();
            var topCategory = categorySpending.OrderByDescending(cs => cs.Amount).FirstOrDefault()?.Category ?? "";

            var spendingOverTime = receipts
                .OrderBy(r => r.Date)
                .Select(r => new SpendingOverTimeDto
                {
                    Date = r.Date,
                    Total = r.Total,
                    Store = r.Store.Name
                })
                .ToList();

            var priceChanges = await GetPriceChangesAsync(30);

            return new AnalyticsDto
            {
                TotalSpent = totalSpent,
                TotalReceipts = totalReceipts,
                AveragePerTrip = averagePerTrip,
                TopCategory = topCategory,
                CategorySpending = categorySpending,
                SpendingOverTime = spendingOverTime,
                PriceChanges = priceChanges
            };
        }

        public async Task<List<CategorySpendingDto>> GetCategorySpendingAsync()
        {
            var items = await _context.ReceiptItems
                    .Select(item => new { item.Category, item.TotalPrice })
                    .ToListAsync();

            var categorySpending = items
                .GroupBy(item => item.Category)
                .Select(group => new CategorySpendingDto
                {
                    Category = group.Key,
                    Amount = group.Sum(item => item.TotalPrice)
                })
                .OrderByDescending(cs => cs.Amount) // This now happens in memory
                .ToList();

            return categorySpending;
        }

        public async Task<List<SpendingOverTimeDto>> GetSpendingOverTimeAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var query = _context.Receipts
                .Include(r => r.Store)
                .AsQueryable();

            if (startDate.HasValue)
                query = query.Where(r => r.Date >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(r => r.Date <= endDate.Value);

            var spendingOverTime = await query
                .OrderBy(r => r.Date)
                .Select(r => new SpendingOverTimeDto
                {
                    Date = r.Date,
                    Total = r.Total,
                    Store = r.Store.Name
                })
                .ToListAsync();

            return spendingOverTime;
        }

        public async Task<List<PriceChangeDto>> GetPriceChangesAsync(int days = 30)
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-days);

            var priceChanges = new List<PriceChangeDto>();

            // Get all items that have multiple price entries
            var itemsWithMultiplePrices = await _context.PriceHistories
                .Where(ph => ph.Date >= cutoffDate)
                .GroupBy(ph => ph.ItemName)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToListAsync();

            foreach (var itemName in itemsWithMultiplePrices)
            {
                var prices = await _context.PriceHistories
                    .Include(ph => ph.Store)
                    .Where(ph => ph.ItemName == itemName && ph.Date >= cutoffDate)
                    .OrderBy(ph => ph.Date)
                    .ToListAsync();

                if (prices.Count >= 2)
                {
                    var latest = prices.Last();
                    var previous = prices[prices.Count - 2];

                    if (latest.Price != previous.Price)
                    {
                        var changePercentage = ((latest.Price - previous.Price) / previous.Price) * 100;

                        priceChanges.Add(new PriceChangeDto
                        {
                            ItemName = itemName,
                            PreviousPrice = previous.Price,
                            CurrentPrice = latest.Price,
                            ChangePercentage = changePercentage,
                            PreviousStore = previous.Store.Name,
                            CurrentStore = latest.Store.Name,
                            PreviousDate = previous.Date,
                            CurrentDate = latest.Date
                        });
                    }
                }
            }

            return priceChanges.OrderByDescending(pc => Math.Abs(pc.ChangePercentage)).ToList();
        }

        public async Task<List<PriceTrackingDto>> GetPriceTrackingAsync(string? itemName = null)
        {
            var query = _context.PriceHistories
                .Include(ph => ph.Store)
                .AsQueryable();

            if (!string.IsNullOrEmpty(itemName))
            {
                query = query.Where(ph => ph.ItemName.ToLower().Contains(itemName.ToLower()));
            }

            var priceData = await query
                .OrderBy(ph => ph.ItemName)
                .ThenBy(ph => ph.Date)
                .ToListAsync();

            var priceTracking = priceData
                .GroupBy(ph => ph.ItemName)
                .Select(g => new PriceTrackingDto
                {
                    ItemName = g.Key,
                    Prices = g.Select(ph => new PricePointDto
                    {
                        Date = ph.Date,
                        Price = ph.Price,
                        Store = ph.Store.Name
                    }).ToList()
                })
                .ToList();

            return priceTracking;
        }
    }
}
