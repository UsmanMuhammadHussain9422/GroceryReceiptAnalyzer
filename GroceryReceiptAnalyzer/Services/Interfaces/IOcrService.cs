using GroceryReceiptAnalyzer.Models.DTOs;

namespace GroceryReceiptAnalyzer.Services.Interfaces
{
    public interface IOcrService
    {
        Task<string> ExtractTextAsync(byte[] imageData);
        Task<string> ExtractTextAsync(Stream imageStream);
        Task<ReceiptDto> ExtractTextAsync(IFormFile imageStream);
    }
}