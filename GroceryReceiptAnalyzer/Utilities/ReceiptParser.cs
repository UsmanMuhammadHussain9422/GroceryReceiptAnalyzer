using System.Text.RegularExpressions;
using GroceryReceiptAnalyzer.Models.DTOs;

namespace GroceryReceiptAnalyzer.Utilities
{
    public static class ReceiptParser
    {
        private static readonly Dictionary<string, string> StorePatterns = new()
        {
            { @"WAL.*MART|WALMART", "Walmart" },
            { @"TARGET", "Target" },
            { @"KROGER", "Kroger" },
            { @"SAFEWAY", "Safeway" },
            { @"COSTCO", "Costco" },
            { @"WHOLE\s*FOODS", "Whole Foods" },
            { @"TRADER\s*JOE", "Trader Joe's" }
        };

        private static readonly Dictionary<string, string> CategoryMappings = new()
        {
            // Produce
            { @"APPLE|BANANA|ORANGE|GRAPE|STRAWBERR|BLUEBERR|LETTUCE|SPINACH|TOMATO|ONION|CARROT|CELERY|BROCCOLI|CAULIFLOWER|PEPPER|POTATO|AVOCADO", "Produce" },
            
            // Dairy
            { @"MILK|CHEESE|YOGURT|BUTTER|CREAM|SOUR\s*CREAM|COTTAGE\s*CHEESE", "Dairy" },
            
            // Meat
            { @"BEEF|CHICKEN|PORK|TURKEY|FISH|SALMON|TUNA|GROUND|STEAK|BACON|HAM|SAUSAGE", "Meat" },
            
            // Pantry/Dry Goods
            { @"RICE|PASTA|BREAD|CEREAL|FLOUR|SUGAR|SALT|PEPPER|SPICE|SAUCE|OIL|VINEGAR|BEAN|LENTIL", "Pantry" },
            
            // Frozen
            { @"FROZEN|ICE\s*CREAM|PIZZA.*FROZEN", "Frozen" },
            
            // Beverages
            { @"SODA|JUICE|WATER|BEER|WINE|COFFEE|TEA", "Beverages" },
            
            // Bakery
            { @"BAKERY|DONUT|MUFFIN|CAKE|COOKIE", "Bakery" },
            
            // Household
            { @"DETERGENT|SOAP|SHAMPOO|TOOTHPASTE|PAPER\s*TOWEL|TOILET\s*PAPER|CLEAN", "Household" }
        };

        public static CreateReceiptDto ParseReceiptText(string ocrText)
        {
            var receipt = new CreateReceiptDto
            {
                Date = DateTime.Today,
                Items = []
            };

            var lines = ocrText.Split('\n', StringSplitOptions.RemoveEmptyEntries);

            // Parse store name
            receipt.StoreName = ExtractStoreName(lines);

            // Parse date
            receipt.Date = ExtractDate(lines);

            // Parse items and total
            var (items, total) = ExtractItemsAndTotal(lines);
            receipt.Items = items;
            receipt.Total = total;

            return receipt;
        }

        private static string ExtractStoreName(string[] lines)
        {
            // Check first few lines for store name patterns
            foreach (var line in lines.Take(10))
            {
                foreach (var pattern in StorePatterns)
                {
                    if (Regex.IsMatch(line, pattern.Key, RegexOptions.IgnoreCase))
                    {
                        return pattern.Value;
                    }
                }
            }

            return "Unknown Store";
        }

        private static DateTime ExtractDate(string[] lines)
        {
            var datePatterns = new[]
            {
                @"(\d{1,2})/(\d{1,2})/(\d{2,4})",
                @"(\d{1,2})-(\d{1,2})-(\d{2,4})",
                @"(\d{2,4})-(\d{1,2})-(\d{1,2})",
                @"(\w{3})\s+(\d{1,2}),?\s+(\d{4})"
            };

            foreach (var line in lines)
            {
                foreach (var pattern in datePatterns)
                {
                    var match = Regex.Match(line, pattern);
                    if (match.Success)
                    {
                        if (DateTime.TryParse(match.Value, out var date))
                        {
                            return date;
                        }
                    }
                }
            }

            return DateTime.Today;
        }

        private static (List<CreateReceiptItemDto>, decimal) ExtractItemsAndTotal(string[] lines)
        {
            var items = new List<CreateReceiptItemDto>();
            decimal total = 0;

            // Patterns to match item lines with prices
            var itemPattern = @"^(.+?)\s+(\d+\.?\d*)\s*$";
            var pricePattern = @"\$?(\d+\.?\d{2})";
            var totalPattern = @"TOTAL.*?(\d+\.?\d{2})";

            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();

                // Skip header lines, empty lines, and common receipt text
                if (string.IsNullOrWhiteSpace(line) ||
                    line.Length < 3 ||
                    Regex.IsMatch(line, @"RECEIPT|THANK\s*YOU|SUBTOTAL|TAX|CHANGE|CASH|CARD", RegexOptions.IgnoreCase))
                {
                    continue;
                }

                // Check for total
                var totalMatch = Regex.Match(line, totalPattern, RegexOptions.IgnoreCase);
                if (totalMatch.Success)
                {
                    if (decimal.TryParse(totalMatch.Groups[1].Value, out var parsedTotal))
                    {
                        total = parsedTotal;
                    }
                    continue;
                }

                // Try to extract item and price
                var priceMatches = Regex.Matches(line, pricePattern);
                if (priceMatches.Count > 0)
                {
                    var lastPriceMatch = priceMatches[^1];
                    if (decimal.TryParse(lastPriceMatch.Groups[1].Value, out var price))
                    {
                        var itemName = line[..lastPriceMatch.Index].Trim();
                        itemName = CleanItemName(itemName);

                        if (!string.IsNullOrWhiteSpace(itemName) && itemName.Length > 2)
                        {
                            items.Add(new CreateReceiptItemDto
                            {
                                Name = itemName,
                                Category = DetermineCategory(itemName),
                                Price = price,
                                Quantity = 1
                            });
                        }
                    }
                }
            }

            // If no total was found, calculate it from items
            if (total == 0 && items.Count > 0)
            {
                total = items.Sum(i => i.Price * i.Quantity);
            }

            return (items, total);
        }

        private static string CleanItemName(string itemName)
        {
            // Remove common prefixes and suffixes
            itemName = Regex.Replace(itemName, @"^\d+\s*", ""); // Remove leading numbers
            itemName = Regex.Replace(itemName, @"\s*\d+\.?\d*\s*$", ""); // Remove trailing prices
            itemName = Regex.Replace(itemName, @"[^\w\s]", " "); // Replace special chars with spaces
            itemName = Regex.Replace(itemName, @"\s+", " "); // Normalize whitespace

            return itemName.Trim().ToTitleCase();
        }

        private static string DetermineCategory(string itemName)
        {
            var upperName = itemName.ToUpper();

            foreach (var category in CategoryMappings)
            {
                if (Regex.IsMatch(upperName, category.Key, RegexOptions.IgnoreCase))
                {
                    return category.Value;
                }
            }

            return "Other";
        }
    }

    public static class StringExtensions
    {
        public static string ToTitleCase(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            var words = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].Length > 0)
                {
                    words[i] = char.ToUpper(words[i][0]) +
                              (words[i].Length > 1 ? words[i][1..].ToLower() : "");
                }
            }

            return string.Join(" ", words);
        }
    }
}
