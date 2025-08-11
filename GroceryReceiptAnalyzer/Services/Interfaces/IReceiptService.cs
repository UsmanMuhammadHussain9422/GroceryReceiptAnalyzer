using GroceryReceiptAnalyzer.Models.DTOs;

namespace GroceryReceiptAnalyzer.Services.Interfaces
{
    public interface IReceiptService
    {
        Task<ReceiptDto> ProcessReceiptImageAsync(IFormFile imageFile);
        Task<ReceiptDto> CreateReceiptAsync(CreateReceiptDto createReceiptDto);
        Task<ReceiptDto?> GetReceiptAsync(int id);
        Task<List<ReceiptDto>> GetReceiptsAsync(int skip = 0, int take = 50);
        Task<bool> DeleteReceiptAsync(int id);
        Task UpdatePriceHistoryAsync(ReceiptDto receipt);
    }
}
