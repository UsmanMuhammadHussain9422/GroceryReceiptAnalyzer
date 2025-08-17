using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System.Text;
using System.Text.Json;
using GroceryReceiptAnalyzer.Models.DTOs;
using GroceryReceiptAnalyzer.Services.Interfaces;
using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using Amazon.Textract;
using Amazon.Textract.Model;

namespace GroceryReceiptAnalyzer.Services.Implementations
{
    public class AmazonBedrockReceiptService : IOcrService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AmazonBedrockReceiptService> _logger;
        private readonly AmazonBedrockRuntimeClient _bedrockClient;
        private readonly AmazonTextractClient? _textractClient;

        public AmazonBedrockReceiptService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<AmazonBedrockReceiptService> logger,
            AmazonBedrockRuntimeClient bedrockClient,
            AmazonTextractClient? textractClient = null)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
            _bedrockClient = bedrockClient;
            _textractClient = textractClient;
        }

        public async Task<ReceiptDto> ExtractTextAsync(IFormFile file)
        {
            var retryCount = 0;
            var maxRetries = 3;
            var baseDelay = TimeSpan.FromSeconds(1);

            while (retryCount < maxRetries)
            {
                try
                {
                    _logger.LogInformation($"Processing receipt image with Amazon Bedrock (attempt {retryCount + 1}): {file.FileName}");

                    var model = _configuration["LLM:Bedrock:Model"] ?? "amazon.nova-pro-v1:0";

                    var structuredData = await ProcessWithAmazonModel(file, model);

                    _logger.LogInformation($"Amazon Bedrock processed receipt with {structuredData.Items?.Count ?? 0} items");
                    return structuredData;
                }
                catch (Exception ex) when (retryCount < maxRetries - 1)
                {
                    retryCount++;
                    var delay = TimeSpan.FromMilliseconds(baseDelay.TotalMilliseconds * Math.Pow(2, retryCount - 1));

                    _logger.LogWarning(ex, $"Attempt {retryCount} failed for {file.FileName}, retrying in {delay.TotalSeconds} seconds");
                    await Task.Delay(delay);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error processing receipt image after {maxRetries} attempts: {file.FileName}");
                    throw new InvalidOperationException($"Failed to process receipt after {maxRetries} attempts: {ex.Message}", ex);
                }
            }

            throw new InvalidOperationException("Unexpected error in retry loop");
        }

        private async Task<ReceiptDto> ProcessWithAmazonModel(IFormFile file, string model)
        {
            _logger.LogInformation($"Using Amazon Bedrock model: {model}");

            if (model.Contains("nova"))
            {
                return await ProcessWithAmazonNova(file, model);
            }
            else if (model.Contains("titan"))
            {
                return await ProcessWithAmazonTitan(file, model);
            }
            else
            {
                throw new NotSupportedException($"Amazon model '{model}' is not supported");
            }
        }

        private async Task<ReceiptDto> ProcessWithAmazonNova(IFormFile file, string model)
        {
            try
            {
                var maxTokens = int.Parse(_configuration["LLM:Bedrock:MaxTokens"] ?? "4000");
                var temperature = float.Parse(_configuration["LLM:Bedrock:Temperature"] ?? "0.1");

                var imageBytes = await ReadFileToBytes(file);
                var base64Image = Convert.ToBase64String(imageBytes);
                var mimeType = GetMimeType(file.FileName);

                // Amazon Nova uses a different request format
                var requestBody = new
                {
                    messages = new[]
                    {
                        new
                        {
                            role = "user",
                            content = new object[]
                            {
                                new
                                {
                                    text = GetVisionPromptForAmazon()
                                },
                                new
                                {
                                    image = new
                                    {
                                        format = GetImageFormat(file.FileName),
                                        source = new
                                        {
                                            bytes = base64Image
                                        }
                                    }
                                }
                            }
                        }
                    },
                    inferenceConfig = new
                    {
                        max_new_tokens = maxTokens,
                        temperature = temperature,
                        top_p = 0.9
                    }
                };

                var requestBodyJson = System.Text.Json.JsonSerializer.Serialize(requestBody);

                var request = new InvokeModelRequest
                {
                    ModelId = model,
                    Body = new MemoryStream(Encoding.UTF8.GetBytes(requestBodyJson)),
                    ContentType = "application/json"
                };

                _logger.LogInformation($"Invoking Amazon Nova model with image size: {imageBytes.Length} bytes");

                var response = await _bedrockClient.InvokeModelAsync(request);

                using var reader = new StreamReader(response.Body);
                var responseContent = await reader.ReadToEndAsync();

                _logger.LogDebug($"Amazon Nova response: {responseContent}");

                var novaResponse = System.Text.Json.JsonSerializer.Deserialize<AmazonNovaResponse>(responseContent);
                var jsonContent = novaResponse?.output?.message?.content?.FirstOrDefault()?.text;

                if (string.IsNullOrEmpty(jsonContent))
                    throw new InvalidOperationException("No content received from Amazon Nova");

                return ParseLlmResponse(jsonContent, file.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error calling Amazon Nova model: {model}");
                throw;
            }
        }

        private async Task<ReceiptDto> ProcessWithAmazonTitan(IFormFile file, string model)
        {
            try
            {
                // For Titan text models, we need OCR preprocessing since they don't support vision
                string ocrText;

                if (_textractClient != null)
                {
                    _logger.LogInformation("Using Amazon Textract for OCR preprocessing with Titan model");
                    ocrText = await ExtractTextWithTextract(file);
                }
                else
                {
                    throw new InvalidOperationException("Amazon Titan text models require Amazon Textract for image processing. Please configure Textract client.");
                }

                var maxTokens = int.Parse(_configuration["LLM:Bedrock:MaxTokens"] ?? "4000");
                var temperature = float.Parse(_configuration["LLM:Bedrock:Temperature"] ?? "0.1");

                var prompt = GetTextParsingPromptForTitan(ocrText);

                // Amazon Titan request format
                var requestBody = new
                {
                    inputText = prompt,
                    textGenerationConfig = new
                    {
                        maxTokenCount = maxTokens,
                        temperature = temperature,
                        topP = 0.9,
                        stopSequences = new[] { "Human:", "Assistant:" }
                    }
                };

                var requestBodyJson = System.Text.Json.JsonSerializer.Serialize(requestBody);

                var request = new InvokeModelRequest
                {
                    ModelId = model,
                    Body = new MemoryStream(Encoding.UTF8.GetBytes(requestBodyJson)),
                    ContentType = "application/json"
                };

                _logger.LogInformation($"Invoking Amazon Titan model with OCR text length: {ocrText.Length} characters");

                var response = await _bedrockClient.InvokeModelAsync(request);

                using var reader = new StreamReader(response.Body);
                var responseContent = await reader.ReadToEndAsync();

                _logger.LogDebug($"Amazon Titan response: {responseContent}");

                var titanResponse = System.Text.Json.JsonSerializer.Deserialize<AmazonTitanResponse>(responseContent);
                var jsonContent = titanResponse?.results?.FirstOrDefault()?.outputText;

                if (string.IsNullOrEmpty(jsonContent))
                    throw new InvalidOperationException("No content received from Amazon Titan");

                return ParseLlmResponse(jsonContent, file.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error calling Amazon Titan model: {model}");
                throw;
            }
        }

        private async Task<string> ExtractTextWithTextract(IFormFile file)
        {
            try
            {
                var imageBytes = await ReadFileToBytes(file);

                var request = new DetectDocumentTextRequest
                {
                    Document = new Document
                    {
                        Bytes = new MemoryStream(imageBytes)
                    }
                };

                var response = await _textractClient!.DetectDocumentTextAsync(request);

                var extractedText = new StringBuilder();
                var lines = new List<string>();

                // Group blocks by line and sort by geometry
                var lineBlocks = response.Blocks
                    .Where(b => b.BlockType == "LINE")
                    .OrderBy(b => b.Geometry?.BoundingBox?.Top)
                    .ThenBy(b => b.Geometry?.BoundingBox?.Left)
                    .ToList();

                foreach (var block in lineBlocks)
                {
                    if (!string.IsNullOrWhiteSpace(block.Text))
                    {
                        lines.Add(block.Text.Trim());
                    }
                }

                var result = string.Join("\n", lines);
                _logger.LogInformation($"Textract extracted {result.Length} characters from {lines.Count} lines");

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error using Amazon Textract for OCR");
                throw;
            }
        }

        private string GetVisionPromptForAmazon()
        {
            return @"You are an expert receipt analysis system. Analyze this grocery receipt image and extract all the structured information into JSON format.

INSTRUCTIONS:
1. Carefully examine the entire receipt image
2. Extract the store name from the header
3. Find the date of purchase (convert to YYYY-MM-DD format)
4. Identify all purchased items with their prices
5. Categorize each item appropriately (Produce, Dairy, Meat, Bakery, Beverages, Frozen, Household, Personal Care, etc.)
6. Find the total amount
7. For quantities, use 1 if not clearly specified
8. Clean up item names (remove codes, keep readable names)

IMPORTANT: Respond ONLY with valid JSON in exactly this format:

{
  ""storeName"": ""store name from receipt"",
  ""date"": ""YYYY-MM-DD"",
  ""total"": 0.00,
  ""items"": [
    {
      ""name"": ""item name"",
      ""category"": ""category"",
      ""price"": 0.00,
      ""quantity"": 1,
      ""totalPrice"": 0.00
    }
  ]
}

Analyze the receipt image now:";
        }

        private string GetTextParsingPromptForTitan(string ocrText)
        {
            return $@"You are an expert at parsing grocery receipt data. Below is OCR text extracted from a receipt. Parse it into structured JSON format.

OCR Text:
{ocrText}

Instructions:
- Extract store name, date, items, and total
- Clean up item names and categorize appropriately
- Convert dates to YYYY-MM-DD format
- Use decimal format for prices
- Set quantity to 1 if not specified
- Calculate totalPrice = price × quantity

Respond with valid JSON only:

{{
  ""storeName"": ""store name"",
  ""date"": ""YYYY-MM-DD"",
  ""total"": 0.00,
  ""items"": [
    {{
      ""name"": ""item name"",
      ""category"": ""category"",
      ""price"": 0.00,
      ""quantity"": 1,
      ""totalPrice"": 0.00
    }}
  ]
}}

JSON:";
        }

        private ReceiptDto ParseLlmResponse(string jsonResponse, string fileName)
        {
            try
            {
                // Clean up the JSON response
                var cleanJson = jsonResponse.Trim();

                // Remove markdown formatting
                if (cleanJson.StartsWith("```json"))
                {
                    cleanJson = cleanJson.Substring(7);
                }
                if (cleanJson.StartsWith("```"))
                {
                    cleanJson = cleanJson.Substring(3);
                }
                if (cleanJson.EndsWith("```"))
                {
                    cleanJson = cleanJson.Substring(0, cleanJson.Length - 3);
                }

                cleanJson = cleanJson.Trim();

                // Try to extract JSON from text if it's embedded
                var jsonStart = cleanJson.IndexOf('{');
                var jsonEnd = cleanJson.LastIndexOf('}');

                if (jsonStart >= 0 && jsonEnd > jsonStart)
                {
                    cleanJson = cleanJson.Substring(jsonStart, jsonEnd - jsonStart + 1);
                }

                _logger.LogDebug($"Parsing JSON: {cleanJson}");

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                };

                var parsedData = System.Text.Json.JsonSerializer.Deserialize<LlmReceiptResponse>(cleanJson, options);

                if (parsedData == null)
                    throw new InvalidOperationException("Failed to parse LLM response - null result");

                // Validate required fields
                if (parsedData.Items == null || !parsedData.Items.Any())
                {
                    _logger.LogWarning("No items found in receipt, creating empty receipt");
                    parsedData.Items = new List<LlmReceiptItem>();
                }

                return new ReceiptDto
                {
                    StoreName = !string.IsNullOrWhiteSpace(parsedData.StoreName) ? parsedData.StoreName : "Unknown Store",
                    Date = ParseDate(parsedData.Date),
                    Total = parsedData.Total,
                    ImagePath = $"uploads/{fileName}",
                    Items = parsedData.Items.Select(item => new ReceiptItemDto
                    {
                        Name = !string.IsNullOrWhiteSpace(item.Name) ? item.Name : "Unknown Item",
                        Category = !string.IsNullOrWhiteSpace(item.Category) ? item.Category : "Other",
                        Price = item.Price,
                        Quantity = item.Quantity > 0 ? item.Quantity : 1,
                        TotalPrice = item.TotalPrice > 0 ? item.TotalPrice : item.Price * Math.Max(item.Quantity, 1)
                    }).ToList()
                };
            }
            catch (System.Text.Json.JsonException ex)
            {
                _logger.LogError(ex, $"JSON parsing error. Response: {jsonResponse}");
                throw new InvalidOperationException($"Failed to parse JSON response: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to parse LLM response: {jsonResponse}");
                throw new InvalidOperationException($"Failed to parse LLM response: {ex.Message}");
            }
        }

        private DateTime ParseDate(string? dateString)
        {
            if (string.IsNullOrEmpty(dateString))
                return DateTime.Now;

            var formats = new[]
            {
                "yyyy-MM-dd", "dd.MM.yyyy", "MM/dd/yyyy", "dd/MM/yyyy",
                "yyyy/MM/dd", "dd-MM-yyyy", "MM-dd-yyyy", "yyyy-M-d",
                "d.M.yyyy", "M/d/yyyy", "d/M/yyyy"
            };

            foreach (var format in formats)
            {
                if (DateTime.TryParseExact(dateString, format, null, System.Globalization.DateTimeStyles.None, out var date))
                {
                    return date;
                }
            }

            if (DateTime.TryParse(dateString, out var generalDate))
            {
                return generalDate;
            }

            _logger.LogWarning($"Could not parse date: {dateString}, using current date");
            return DateTime.Now;
        }

        private static async Task<byte[]> ReadFileToBytes(IFormFile file)
        {
            using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }

        private static string GetMimeType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };
        }

        private static string GetImageFormat(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "jpeg",
                ".png" => "png",
                ".gif" => "gif",
                ".bmp" => "bmp",
                ".webp" => "webp",
                _ => "jpeg"
            };
        }

        // Interface implementations for compatibility
        public Task<string> ExtractTextAsync(byte[] imageData)
        {
            throw new NotImplementedException("Use ExtractTextAsync(IFormFile) instead");
        }

        public Task<string> ExtractTextAsync(Stream imageStream)
        {
            throw new NotImplementedException("Use ExtractTextAsync(IFormFile) instead");
        }
    }

    // Amazon Nova Response Models
    public class AmazonNovaResponse
    {
        public NovaOutput? output { get; set; }
        public NovaUsage? usage { get; set; }
    }

    public class NovaOutput
    {
        public NovaMessage? message { get; set; }
    }

    public class NovaMessage
    {
        public NovaContent[]? content { get; set; }
        public string? role { get; set; }
    }

    public class NovaContent
    {
        public string? text { get; set; }
    }

    public class NovaUsage
    {
        public int inputTokens { get; set; }
        public int outputTokens { get; set; }
        public int totalTokens { get; set; }
    }

    // Amazon Titan Response Models
    public class AmazonTitanResponse
    {
        public TitanResult[]? results { get; set; }
        public int? inputTextTokenCount { get; set; }
    }

    public class TitanResult
    {
        public string? outputText { get; set; }
        public int? tokenCount { get; set; }
        public string? completionReason { get; set; }
    }
}