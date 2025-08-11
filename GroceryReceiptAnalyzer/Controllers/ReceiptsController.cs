using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using GroceryReceiptAnalyzer.Models.DTOs;
using GroceryReceiptAnalyzer.Services.Interfaces;
using GroceryReceiptAnalyzer.Hubs;

namespace GroceryReceiptAnalyzer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReceiptsController : ControllerBase
    {
        private readonly IReceiptService _receiptService;
        private readonly IHubContext<ProcessingHub> _hubContext;
        private readonly ILogger<ReceiptsController> _logger;

        public ReceiptsController(
            IReceiptService receiptService,
            IHubContext<ProcessingHub> hubContext,
            ILogger<ReceiptsController> logger)
        {
            _receiptService = receiptService;
            _hubContext = hubContext;
            _logger = logger;
        }

        /// <summary>
        /// Upload receipt images for OCR processing
        /// </summary>
        [HttpPost("upload")]
        public async Task<ActionResult<List<ReceiptDto>>> UploadReceipts([FromForm] List<IFormFile> files)
        {
            if (files == null || !files.Any())
            {
                return BadRequest("No files uploaded");
            }

            var results = new List<ReceiptDto>();
            var connectionId = HttpContext.Request.Headers["SignalR-ConnectionId"].FirstOrDefault();

            try
            {
                await _hubContext.Clients.Client(connectionId ?? "").SendAsync("ProcessingStarted", files.Count);

                for (int i = 0; i < files.Count; i++)
                {
                    var file = files[i];

                    try
                    {
                        await _hubContext.Clients.Client(connectionId ?? "")
                            .SendAsync("ProcessingProgress", i + 1, files.Count, $"Processing {file.FileName}");

                        var receipt = await _receiptService.ProcessReceiptImageAsync(file);
                        results.Add(receipt);

                        _logger.LogInformation($"Successfully processed receipt: {file.FileName}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to process receipt: {file.FileName}");
                        await _hubContext.Clients.Client(connectionId ?? "")
                            .SendAsync("ProcessingError", $"Failed to process {file.FileName}: {ex.Message}");
                    }
                }

                await _hubContext.Clients.Client(connectionId ?? "").SendAsync("ProcessingCompleted", results.Count);

                return Ok(results);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during receipt upload processing");
                await _hubContext.Clients.Client(connectionId ?? "")
                    .SendAsync("ProcessingError", "An error occurred during processing");

                return StatusCode(500, "An error occurred while processing receipts");
            }
        }

        /// <summary>
        /// Create a receipt manually
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<ReceiptDto>> CreateReceipt([FromBody] CreateReceiptDto createReceiptDto)
        {
            try
            {
                var receipt = await _receiptService.CreateReceiptAsync(createReceiptDto);
                return CreatedAtAction(nameof(GetReceipt), new { id = receipt.Id }, receipt);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating receipt");
                return StatusCode(500, "An error occurred while creating the receipt");
            }
        }

        /// <summary>
        /// Get a specific receipt by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<ReceiptDto>> GetReceipt(int id)
        {
            try
            {
                var receipt = await _receiptService.GetReceiptAsync(id);

                if (receipt == null)
                {
                    return NotFound();
                }

                return Ok(receipt);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting receipt {id}");
                return StatusCode(500, "An error occurred while retrieving the receipt");
            }
        }

        /// <summary>
        /// Get receipts with pagination
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<List<ReceiptDto>>> GetReceipts([FromQuery] int skip = 0, [FromQuery] int take = 50)
        {
            try
            {
                if (take > 100) take = 100; // Limit max results

                var receipts = await _receiptService.GetReceiptsAsync(skip, take);
                return Ok(receipts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting receipts");
                return StatusCode(500, "An error occurred while retrieving receipts");
            }
        }

        /// <summary>
        /// Delete a receipt
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteReceipt(int id)
        {
            try
            {
                var success = await _receiptService.DeleteReceiptAsync(id);

                if (!success)
                {
                    return NotFound();
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting receipt {id}");
                return StatusCode(500, "An error occurred while deleting the receipt");
            }
        }
    }
}
