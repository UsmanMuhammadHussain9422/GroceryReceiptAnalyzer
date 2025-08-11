namespace GroceryReceiptAnalyzer.Services.Interfaces
{
    public interface IOcrService
    {
        Task<string> ExtractTextAsync(byte[] imageData);
        Task<string> ExtractTextAsync(Stream imageStream);
    }
}