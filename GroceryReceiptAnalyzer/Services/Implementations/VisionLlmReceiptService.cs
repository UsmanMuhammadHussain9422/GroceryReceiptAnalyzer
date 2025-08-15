using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System.Text;
using System.Text.Json;
using GroceryReceiptAnalyzer.Models.DTOs;
using GroceryReceiptAnalyzer.Services.Interfaces;

namespace GroceryReceiptAnalyzer.Services.Implementations
{
    public class VisionLlmReceiptService : IOcrService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<VisionLlmReceiptService> _logger;

        public VisionLlmReceiptService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<VisionLlmReceiptService> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<ReceiptDto> ExtractTextAsync(IFormFile file)
        {
            try
            {
                _logger.LogInformation($"Processing receipt image with vision AI: {file.FileName}");

                var apiProvider = _configuration["LLM:Provider"] ?? "OpenAI";

                var structuredData = apiProvider.ToUpper() switch
                {
                    "OPENAI" => await ProcessWithOpenAIVision(file),
                    "CLAUDE" => await ProcessWithClaudeVision(file),
                    "OLLAMA" => await ProcessWithOllamaVision(file),
                    _ => throw new NotSupportedException($"LLM provider '{apiProvider}' is not supported")
                };

                _logger.LogInformation($"Vision AI processed receipt with {structuredData.Items?.Count ?? 0} items");

                return structuredData;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing receipt image: {file.FileName}");
                throw new InvalidOperationException($"Failed to process receipt: {ex.Message}", ex);
            }
        }

        private async Task<ReceiptDto> ProcessWithOpenAIVision(IFormFile file)
        {
            var apiKey = _configuration["LLM:OpenAI:ApiKey"];
            var model = _configuration["LLM:OpenAI:Model"] ?? "gpt-4o";

            if (string.IsNullOrEmpty(apiKey))
                throw new InvalidOperationException("OpenAI API key not configured");

            // Convert image to base64
            var imageBytes = await ReadFileToBytes(file);
            var base64Image = Convert.ToBase64String(imageBytes);
            var mimeType = GetMimeType(file.FileName);

            var requestBody = new
            {
                model = model,
                messages = new[]
                {
                    new
                    {
                        role = "user",
                        content = new object[]
                        {
                            new
                            {
                                type = "text",
                                text = GetVisionPrompt()
                            },
                            new
                            {
                                type = "image_url",
                                image_url = new
                                {
                                    url = $"data:{mimeType};base64,{base64Image}",
                                    detail = "high"
                                }
                            }
                        }
                    }
                },
                temperature = 0.1,
                max_tokens = 20,
                response_format = new { type = "json_object" }
            };

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

            var response = await _httpClient.PostAsync(
                "https://api.openai.com/v1/chat/completions",
                new StringContent(System.Text.Json.JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json")
            );

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"OpenAI Vision API error: {response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var openAiResponse = System.Text.Json.JsonSerializer.Deserialize<OpenAIResponse>(responseContent);

            var jsonContent = openAiResponse?.choices?.FirstOrDefault()?.message?.content;
            if (string.IsNullOrEmpty(jsonContent))
                throw new InvalidOperationException("No content received from OpenAI Vision");

            return ParseLlmResponse(jsonContent, file.FileName);
        }

        private async Task<ReceiptDto> ProcessWithClaudeVision(IFormFile file)
        {
            var apiKey = _configuration["LLM:Claude:ApiKey"];
            var model = _configuration["LLM:Claude:Model"] ?? "claude-3-haiku-20240307";

            if (string.IsNullOrEmpty(apiKey))
                throw new InvalidOperationException("Claude API key not configured");

            // Convert image to base64
            var imageBytes = await ReadFileToBytes(file);
            var base64Image = Convert.ToBase64String(imageBytes);
            var mediaType = GetMimeType(file.FileName).Split('/')[1]; // Extract format (jpeg, png, etc.)

            var requestBody = new
            {
                model = model,
                max_tokens = 20,
                temperature = 0.1,
                messages = new[]
                {
                    new
                    {
                        role = "user",
                        content = new object[]
                        {
                            new
                            {
                                type = "text",
                                text = GetVisionPrompt()
                            },
                            new
                            {
                                type = "image",
                                source = new
                                {
                                    type = "base64",
                                    media_type = GetMimeType(file.FileName),
                                    data = base64Image
                                }
                            }
                        }
                    }
                }
            };

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
            _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

            var response = await _httpClient.PostAsync(
                "https://api.anthropic.com/v1/messages",
                new StringContent(System.Text.Json.JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json")
            );

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Claude Vision API error: {response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var claudeResponse = System.Text.Json.JsonSerializer.Deserialize<ClaudeResponse>(responseContent);

            var jsonContent = claudeResponse?.content?.FirstOrDefault()?.text;
            if (string.IsNullOrEmpty(jsonContent))
                throw new InvalidOperationException("No content received from Claude Vision");

            return ParseLlmResponse(jsonContent, file.FileName);
        }

        private async Task<ReceiptDto> ProcessWithOllamaVision(IFormFile file)
        {
            var ollamaUrl = _configuration["LLM:Ollama:BaseUrl"] ?? "http://localhost:11434";
            var model = _configuration["LLM:Ollama:VisionModel"] ?? "llava:13b";

            // Convert image to base64
            var imageBytes = await ReadFileToBytes(file);
            var base64Image = Convert.ToBase64String(imageBytes);

            var requestBody = new
            {
                model = model,
                prompt = GetVisionPrompt(),
                images = new[] { base64Image },
                stream = false,
                format = "json",
                options = new
                {
                    temperature = 0.1,
                    num_predict = 2000
                }
            };

            var response = await _httpClient.PostAsync(
                $"{ollamaUrl}/api/generate",
                new StringContent(System.Text.Json.JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json")
            );

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Ollama Vision API error: {response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var ollamaResponse = System.Text.Json.JsonSerializer.Deserialize<OllamaResponse>(responseContent);

            var jsonContent = ollamaResponse?.response;
            if (string.IsNullOrEmpty(jsonContent))
                throw new InvalidOperationException("No content received from Ollama Vision");

            return ParseLlmResponse(jsonContent, file.FileName);
        }

        private string GetVisionPrompt()
        {
            return @"You are an expert receipt analysis system. Analyze this receipt image and extract all the structured information.

IMPORTANT INSTRUCTIONS:
1. Look carefully at the entire receipt image
2. Read all text, numbers, and details visible in the image
3. Extract store name, date, individual items with prices, and total amount
4. Categorize each item logically (Dairy, Produce, Meat, Beverages, Bakery, Frozen, Household, Personal Care, etc.)
5. Handle multiple languages (German, English, or mixed)
6. Clean up item names (remove product codes, quantities from names)
7. If dates are in DD.MM.YYYY format, convert to YYYY-MM-DD
8. For prices, use decimal format (e.g., 3.49 not 3,49)
9. Calculate quantity where visible, otherwise use 1
10. Calculate totalPrice = price × quantity for each item

RESPOND ONLY WITH VALID JSON in this exact format:
{
  ""storeName"": ""extracted store name"",
  ""date"": ""YYYY-MM-DD"",
  ""total"": total_amount_as_number,
  ""items"": [
    {
      ""name"": ""clean item name"",
      ""category"": ""appropriate category"",
      ""price"": unit_price_as_number,
      ""quantity"": quantity_as_number,
      ""totalPrice"": total_price_as_number
    }
  ]
}

Look at this receipt image and extract all the information following the format above.";
        }

        private ReceiptDto ParseLlmResponse(string jsonResponse, string fileName)
        {
            try
            {
                // Clean up the JSON response (remove markdown formatting if present)
                var cleanJson = jsonResponse.Trim();
                if (cleanJson.StartsWith("```json"))
                {
                    cleanJson = cleanJson.Substring(7);
                }
                if (cleanJson.EndsWith("```"))
                {
                    cleanJson = cleanJson.Substring(0, cleanJson.Length - 3);
                }
                cleanJson = cleanJson.Trim();

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                };

                var parsedData = System.Text.Json.JsonSerializer.Deserialize<LlmReceiptResponse>(cleanJson, options);

                if (parsedData == null)
                    throw new InvalidOperationException("Failed to parse LLM response");

                return new ReceiptDto
                {
                    StoreName = parsedData.StoreName ?? "Unknown Store",
                    Date = ParseDate(parsedData.Date),
                    Total = parsedData.Total,
                    ImagePath = $"uploads/{fileName}",
                    Items = parsedData.Items?.Select(item => new ReceiptItemDto
                    {
                        Name = item.Name ?? "Unknown Item",
                        Category = item.Category ?? "Other",
                        Price = item.Price,
                        Quantity = item.Quantity,
                        TotalPrice = item.TotalPrice
                    }).ToList() ?? new List<ReceiptItemDto>()
                };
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

            // Try to parse various date formats
            var formats = new[]
            {
                "yyyy-MM-dd", "dd.MM.yyyy", "MM/dd/yyyy", "dd/MM/yyyy",
                "yyyy/MM/dd", "dd-MM-yyyy", "MM-dd-yyyy", "yyyy-M-d", "d.M.yyyy"
            };

            foreach (var format in formats)
            {
                if (DateTime.TryParseExact(dateString, format, null, System.Globalization.DateTimeStyles.None, out var date))
                {
                    return date;
                }
            }

            // Try general parsing as fallback
            if (DateTime.TryParse(dateString, out var generalDate))
            {
                return generalDate;
            }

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

        public Task<string> ExtractTextAsync(byte[] imageData)
        {
            throw new NotImplementedException();
        }

        public Task<string> ExtractTextAsync(Stream imageStream)
        {
            throw new NotImplementedException();
        }
    }

    // Response models for different LLM providers
    public class OpenAIResponse
    {
        public Choice[]? choices { get; set; }
    }

    public class Choice
    {
        public Message? message { get; set; }
    }

    public class Message
    {
        public string? content { get; set; }
    }

    public class ClaudeResponse
    {
        public ClaudeContent[]? content { get; set; }
    }

    public class ClaudeContent
    {
        public string? text { get; set; }
    }

    public class OllamaResponse
    {
        public string? response { get; set; }
    }

    // LLM response structure
    public class LlmReceiptResponse
    {
        public string? StoreName { get; set; }
        public string? Date { get; set; }
        public decimal Total { get; set; }
        public List<LlmReceiptItem>? Items { get; set; }
    }

    public class LlmReceiptItem
    {
        public string? Name { get; set; }
        public string? Category { get; set; }
        public decimal Price { get; set; }
        public long Quantity { get; set; }
        public decimal TotalPrice { get; set; }
    }
}