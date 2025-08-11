using GroceryReceiptAnalyzer.Services.Interfaces;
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
        private readonly ILogger<TesseractOcrService> _logger;

        public TesseractOcrService(ILogger<TesseractOcrService> logger)
        {
            _logger = logger;

            try
            {
                // Initialize Tesseract engine with English language data
                _engine = new TesseractEngine(@"./tessdata", "eng", EngineMode.Default);
                _engine.SetVariable("tessedit_char_whitelist", "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz.,$()- /");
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
                var processedImageData = await PreprocessImageAsync(imageStream);

                // Perform OCR
                using var img = Pix.LoadFromMemory(processedImageData);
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
    }
}
