using Microsoft.AspNetCore.Mvc;
using GroceryReceiptAnalyzer.Models.DTOs;
using GroceryReceiptAnalyzer.Services.Interfaces;

namespace GroceryReceiptAnalyzer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AnalyticsController : ControllerBase
    {
        private readonly IAnalyticsService _analyticsService;
        private readonly ILogger<AnalyticsController> _logger;

        public AnalyticsController(IAnalyticsService analyticsService, ILogger<AnalyticsController> logger)
        {
            _analyticsService = analyticsService;
            _logger = logger;
        }

        /// <summary>
        /// Get comprehensive analytics data
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<AnalyticsDto>> GetAnalytics()
        {
            try
            {
                var analytics = await _analyticsService.GetAnalyticsAsync();
                return Ok(analytics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting analytics");
                return StatusCode(500, "An error occurred while retrieving analytics");
            }
        }

        [HttpGet("health")]
        public ActionResult<bool> GetHealth()
        {
            try
            {
                return Ok(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Connection Health");
                return StatusCode(500, "An error occurred while retrieving connection health status.");
            }
        }

        /// <summary>
        /// Get spending breakdown by category
        /// </summary>
        [HttpGet("category-spending")]
        public async Task<ActionResult<List<CategorySpendingDto>>> GetCategorySpending()
        {
            try
            {
                var categorySpending = await _analyticsService.GetCategorySpendingAsync();
                return Ok(categorySpending);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting category spending");
                return StatusCode(500, "An error occurred while retrieving category spending data");
            }
        }

        /// <summary>
        /// Get spending data over time
        /// </summary>
        [HttpGet("spending-over-time")]
        public async Task<ActionResult<List<SpendingOverTimeDto>>> GetSpendingOverTime(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            try
            {
                var spendingOverTime = await _analyticsService.GetSpendingOverTimeAsync(startDate, endDate);
                return Ok(spendingOverTime);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting spending over time");
                return StatusCode(500, "An error occurred while retrieving spending data");
            }
        }

        /// <summary>
        /// Get price changes for items
        /// </summary>
        [HttpGet("price-changes")]
        public async Task<ActionResult<List<PriceChangeDto>>> GetPriceChanges([FromQuery] int days = 30)
        {
            try
            {
                var priceChanges = await _analyticsService.GetPriceChangesAsync(days);
                return Ok(priceChanges);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting price changes");
                return StatusCode(500, "An error occurred while retrieving price changes");
            }
        }

        /// <summary>
        /// Get price tracking data for items
        /// </summary>
        [HttpGet("price-tracking")]
        public async Task<ActionResult<List<PriceTrackingDto>>> GetPriceTracking([FromQuery] string? itemName = null)
        {
            try
            {
                var priceTracking = await _analyticsService.GetPriceTrackingAsync(itemName);
                return Ok(priceTracking);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting price tracking data");
                return StatusCode(500, "An error occurred while retrieving price tracking data");
            }
        }
    }
}
