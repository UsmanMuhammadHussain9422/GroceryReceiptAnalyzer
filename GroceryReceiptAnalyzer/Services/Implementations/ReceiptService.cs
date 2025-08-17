using Microsoft.EntityFrameworkCore;
using AutoMapper;
using GroceryReceiptAnalyzer.Data;
using GroceryReceiptAnalyzer.Models.Entities;
using GroceryReceiptAnalyzer.Models.DTOs;
using GroceryReceiptAnalyzer.Services.Interfaces;
using GroceryReceiptAnalyzer.Utilities;

namespace GroceryReceiptAnalyzer.Services.Implementations
{
    public class ReceiptService : IReceiptService
    {
        private readonly ApplicationDbContext _context;
        private readonly IOcrService _ocrService;
        private readonly IMapper _mapper;
        private readonly ILogger<ReceiptService> _logger;
        private readonly string _uploadsPath;

        public ReceiptService(
            ApplicationDbContext context,
            IOcrService ocrService,
            IMapper mapper,
            ILogger<ReceiptService> logger,
            IWebHostEnvironment environment)
        {
            _context = context;
            _ocrService = ocrService;
            _mapper = mapper;
            _logger = logger;
            _uploadsPath = Path.Combine(environment.WebRootPath ?? "wwwroot", "uploads");

            Directory.CreateDirectory(_uploadsPath);
        }

        public async Task<ReceiptDto> ProcessReceiptImageAsync(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
                throw new ArgumentException("Invalid image file");

            try
            {
                // Save the uploaded file
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(imageFile.FileName)}";
                var filePath = Path.Combine(_uploadsPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                // Extract text using OCR
                ReceiptDto extractedReceiptDto;
                using (var stream = imageFile.OpenReadStream())
                {
                    extractedReceiptDto = await _ocrService.ExtractTextAsync(imageFile);
                }



                // Convert the extracted ReceiptDto to CreateReceiptDto for saving
                var createReceiptDto = new CreateReceiptDto
                {
                    StoreName = extractedReceiptDto.StoreName,
                    Date = extractedReceiptDto.Date,
                    Total = extractedReceiptDto.Total,
                    Items = extractedReceiptDto.Items.Select(item => new CreateReceiptItemDto
                    {
                        Name = item.Name,
                        Category = item.Category,
                        Price = item.Price,
                        Quantity = (int)item.Quantity // Convert long to int
                    }).ToList()
                };

                // Create the receipt in database
                var savedReceiptDto = await CreateReceiptInternalAsync(createReceiptDto, filePath);

                // Update price history
                await UpdatePriceHistoryAsync(extractedReceiptDto);

                return savedReceiptDto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing receipt image");
                throw;
            }
        }

        public async Task<ReceiptDto> CreateReceiptAsync(CreateReceiptDto createReceiptDto)
        {
            return await CreateReceiptInternalAsync(createReceiptDto);
        }

        private async Task<ReceiptDto> CreateReceiptInternalAsync(CreateReceiptDto createReceiptDto, string? imagePath = null, string? rawOcrText = null)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Find or create store
                var store = await _context.Stores
                    .FirstOrDefaultAsync(s => s.Name.ToLower() == createReceiptDto.StoreName.ToLower());

                if (store == null)
                {
                    store = new Store { Name = createReceiptDto.StoreName };
                    _context.Stores.Add(store);
                    await _context.SaveChangesAsync();
                }

                // Create receipt
                var receipt = new Receipt
                {
                    StoreId = store.Id,
                    Date = createReceiptDto.Date,
                    Total = createReceiptDto.Total,
                    ImagePath = imagePath,
                    RawOcrText = rawOcrText
                };

                _context.Receipts.Add(receipt);
                await _context.SaveChangesAsync();

                // Create receipt items
                foreach (var itemDto in createReceiptDto.Items)
                {
                    var item = new ReceiptItem
                    {
                        ReceiptId = receipt.Id,
                        Name = itemDto.Name,
                        Category = itemDto.Category,
                        Price = itemDto.Price,
                        Quantity = itemDto.Quantity
                    };

                    _context.ReceiptItems.Add(item);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Return the created receipt with all related data
                return await GetReceiptAsync(receipt.Id)
                    ?? throw new InvalidOperationException("Failed to retrieve created receipt");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<ReceiptDto?> GetReceiptAsync(int id)
        {
            var receipt = await _context.Receipts
                .Include(r => r.Store)
                .Include(r => r.Items)
                .FirstOrDefaultAsync(r => r.Id == id);

            return receipt == null ? null : _mapper.Map<ReceiptDto>(receipt);
        }

        public async Task<List<ReceiptDto>> GetReceiptsAsync(int skip = 0, int take = 50)
        {
            var receipts = await _context.Receipts
                .Include(r => r.Store)
                .Include(r => r.Items)
                .OrderByDescending(r => r.Date)
                .Skip(skip)
                .Take(take)
                .ToListAsync();

            return _mapper.Map<List<ReceiptDto>>(receipts);
        }

        public async Task<bool> DeleteReceiptAsync(int id)
        {
            var receipt = await _context.Receipts.FindAsync(id);
            if (receipt == null) return false;

            // Delete associated image file if it exists
            if (!string.IsNullOrEmpty(receipt.ImagePath) && File.Exists(receipt.ImagePath))
            {
                try
                {
                    File.Delete(receipt.ImagePath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Failed to delete image file: {receipt.ImagePath}");
                }
            }

            _context.Receipts.Remove(receipt);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task UpdatePriceHistoryAsync(ReceiptDto receipt)
        {
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.Name == receipt.StoreName);
            if (store == null) return;

            foreach (var item in receipt.Items)
            {
                // Check if we already have a price history entry for this item on this date
                var existingEntry = await _context.PriceHistories
                    .FirstOrDefaultAsync(ph => ph.ItemName == item.Name &&
                                             ph.StoreId == store.Id &&
                                             ph.Date.Date == receipt.Date.Date);

                if (existingEntry == null)
                {
                    var priceHistory = new PriceHistory
                    {
                        ItemName = item.Name,
                        StoreId = store.Id,
                        Price = item.Price,
                        Date = receipt.Date
                    };

                    _context.PriceHistories.Add(priceHistory);
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}
