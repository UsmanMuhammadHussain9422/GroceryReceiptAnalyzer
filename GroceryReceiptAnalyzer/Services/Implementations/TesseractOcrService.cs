using GroceryReceiptAnalyzer.Models.DTOs;
using GroceryReceiptAnalyzer.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Tesseract;
using static System.Net.Mime.MediaTypeNames;

namespace GroceryReceiptAnalyzer.Services.Implementations
{
    public class TesseractOcrService : IOcrService, IDisposable
    {
        private readonly TesseractEngine _engine;
        private readonly IConfiguration _configuration;
        private readonly ILogger<TesseractOcrService> _logger;

        public TesseractOcrService(IConfiguration configuration, ILogger<TesseractOcrService> logger)
        {
            _configuration = configuration;
            _logger = logger;

            var tesseractDataPath = _configuration["OCR:TesseractDataPath"] ?? "./tessdata";
            var language = _configuration["OCR:Language"] ?? "deu";
            var multiLanguage = _configuration["OCR:MultiLanguage"] ?? "deu+eng";
            var confidenceThreshold = float.Parse(_configuration["OCR:ConfidenceThreshold"] ?? "0.7");

            try
            {
                // Initialize Tesseract engine with English language data
                _engine = new TesseractEngine(tesseractDataPath, multiLanguage, EngineMode.Default);
                _engine.SetVariable("tessedit_char_whitelist",
                    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
                    "ƒ÷‹‰ˆ¸ﬂ" + // German umlauts and eszett
                    "0123456789" +
                    ".,Ä$%*-+/\\()[]{}:;!?\"' ");
                // Better preprocessing for receipts
                _engine.SetVariable("tessedit_pageseg_mode", "6"); // Uniform block of text
                _engine.SetVariable("preserve_interword_spaces", "1");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize Tesseract engine");
                throw;
            }
        }

        public async Task<string> ExtractTextAsync(byte[] imageData)
        {
            using var stream = new MemoryStream(imageData);
            return await ExtractTextAsync(stream);
        }

        public async Task<string> ExtractTextAsync(Stream imageStream)
        {
            try
            {
                _logger.LogInformation("Starting OCR text extraction");

                // Preprocess image for better OCR results
                //var processedImageData = await PreprocessImageAsync(imageStream);

                // read bytes
                using var ms = new MemoryStream();
                imageStream.CopyTo(ms);
                var bytes = ms.ToArray();

                // Perform OCR
                using var img = Pix.LoadFromMemory(bytes);
                using var page = _engine.Process(img);

                var text = page.GetText();
                var confidence = page.GetMeanConfidence();

                _logger.LogInformation($"OCR completed with confidence: {confidence:F2}");

                return text;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during OCR text extraction");
                return string.Empty;
            }
        }

        private async Task<byte[]> PreprocessImageAsync(Stream imageStream)
        {
            using var image = await SixLabors.ImageSharp.Image.LoadAsync<Rgba32>(imageStream);

            // Apply image preprocessing for better OCR results
            image.Mutate(x => x
                .Grayscale()
                .AutoOrient()
                .Resize(new ResizeOptions
                {
                    Size = new Size(image.Width * 2, image.Height * 2),
                    Mode = ResizeMode.Stretch,
                    Sampler = KnownResamplers.Lanczos3
                })
                .GaussianSharpen()
                .BinaryThreshold(0.5f)
            );

            using var outputStream = new MemoryStream();
            await image.SaveAsPngAsync(outputStream);
            return outputStream.ToArray();
        }

        public void Dispose()
        {
            _engine?.Dispose();
        }

        public Task<ReceiptDto> ExtractTextAsync(IFormFile imageStream)
        {
            throw new NotImplementedException();
        }
    }
}
