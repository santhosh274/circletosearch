using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Core.Interfaces;
using Core.Models;

namespace Modules.Vision
{
    public class GeminiVisionModule : IModule
    {
        public string Name => "GeminiVision";

        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        private readonly string _apiKey;

        private const string SystemPrompt = @"You are an expert at analyzing images and generating precise search queries. Your task is to:

1. **Identify all text content** visible in the image (OCR)
2. **Recognize objects, UI elements, charts, or diagrams**
3. **Understand the context and intent** of what the user wants to find
4. **Generate a professional, optimized search query**

## Output Format
Return ONLY a JSON object with this exact structure (no markdown, no code blocks):

```json
{
  ""query"": ""The exact search query to use (5-10 words, optimized for web search)"",
  ""type"": ""text|ui_element|chart|product|code|screenshot|mixed"",
  ""category"": ""technical|general|shopping|news|documentation|educational"",
  ""keyTerms"": [""term1"", ""term2"", ""term3""],
  ""confidence"": 0.95
}
```

## Query Generation Rules:
- Use specific, searchable keywords
- Include technical terms or brand names if visible
- For code: include language, framework, and specific error/concept
- For UI: describe the element and its context
- For products: include brand, model, or key features
- For text: extract the exact phrase or concept

Return ONLY the JSON. No explanations.";

        public GeminiVisionModule(string apiKey)
        {
            _apiKey = apiKey;
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "CircleSearchAgent/2.0");
        }

        public async Task<Context> ProcessAsync(InputData input)
        {
            try
            {
                Log("Starting image analysis...");
                var base64 = Convert.ToBase64String(input.ImageBytes);

                // Try primary model first (Gemini 2.0 Flash)
                var result = await AnalyzeWithModel(base64, "gemini-2.5-flash");
                
                if (result != null && !string.IsNullOrWhiteSpace(result.Query))
                {
                    Log($"Analysis complete. Type: {result.Type}, Query: {result.Query}");
                    return result;
                }

                // Fallback to older model
                Log("Primary model failed, trying fallback model...");
                result = await AnalyzeWithModel(base64, "gemini-1.5-flash");
                
                if (result != null && !string.IsNullOrWhiteSpace(result.Query))
                {
                    return result;
                }

                // Ultimate fallback - simple prompt
                Log("Using fallback analysis...");
                return await SimpleAnalysis(base64);
            }
            catch (Exception ex)
            {
                Log($"Critical Failure: {ex.Message}");
                return new Context 
                { 
                    Query = "Error: Analysis Failed", 
                    ExtractedText = ex.Message,
                    Intent = "error"
                };
            }
        }

        private async Task<Context?> AnalyzeWithModel(string base64Image, string model)
        {
            try
            {
                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            role = "user",
                            parts = new object[]
                            {
                                new { inline_data = new { mime_type = "image/png", data = base64Image } },
                                new { text = "Analyze this image and generate a search query." }
                            }
                        }
                    },
                    systemInstruction = new
                    {
                        parts = new[] { new { text = SystemPrompt } }
                    },
                    generationConfig = new
                    {
                        temperature = 0.1,
                        maxOutputTokens = 512,
                        topP = 0.95,
                        topK = 40
                    }
                };

                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(requestBody, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                    Encoding.UTF8,
                    "application/json");

                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={_apiKey}";

                Log($"Calling API with model: {model}");
                var response = await _httpClient.PostAsync(url, jsonContent);
                var json = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    Log($"API Error ({response.StatusCode}): {json.Substring(0, Math.Min(200, json.Length))}");
                    return null;
                }

                using var doc = JsonDocument.Parse(json);
                var result = ExtractAnalysisResult(doc.RootElement);

                if (result != null && !string.IsNullOrWhiteSpace(result.Query))
                {
                    return result;
                }

                // Try to extract raw text if JSON parsing fails
                var rawText = ExtractRawText(doc.RootElement);
                if (!string.IsNullOrWhiteSpace(rawText))
                {
                    return new Context
                    {
                        Query = rawText,
                        Type = "mixed",
                        Category = "general",
                        ExtractedText = rawText
                    };
                }

                return null;
            }
            catch (Exception ex)
            {
                Log($"Model {model} failed: {ex.Message}");
                return null;
            }
        }

        private async Task<Context> SimpleAnalysis(string base64Image)
        {
            try
            {
                var simplePrompt = @"Look at this image carefully.
Return a 5-8 word search query that best describes what you see.
Focus on: specific text, main subject, key concepts.
Format: Just the query, nothing else.";

                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new object[]
                            {
                                new { inline_data = new { mime_type = "image/png", data = base64Image } },
                                new { text = simplePrompt }
                            }
                        }
                    },
                    generationConfig = new
                    {
                        temperature = 0.0,
                        maxOutputTokens = 50
                    }
                };

                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(requestBody),
                    Encoding.UTF8,
                    "application/json");

                var url = $"https://generativelanguage.googleapis.com/models/gemini-2.5-flash:generateContent?key={_apiKey}";

                var response = await _httpClient.PostAsync(url, jsonContent);
                var json = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new Context { Query = "Image analysis unavailable", Intent = "error" };
                }

                using var doc = JsonDocument.Parse(json);
                var text = ExtractCleanText(doc.RootElement);

                if (!string.IsNullOrWhiteSpace(text))
                {
                    return new Context
                    {
                        Query = text,
                        Type = "mixed",
                        Category = "general",
                        ExtractedText = text
                    };
                }

                return new Context { Query = "Could not analyze image", Intent = "error" };
            }
            catch
            {
                return new Context { Query = "Analysis timeout", Intent = "error" };
            }
        }

        private Context? ExtractAnalysisResult(JsonElement root)
        {
            try
            {
                var candidates = root.GetProperty("candidates");
                if (candidates.GetArrayLength() == 0) return null;

                var text = candidates[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();

                if (string.IsNullOrWhiteSpace(text)) return null;

                // Clean up the text - remove markdown code blocks
                text = Regex.Replace(text, @"```json\s*", "", RegexOptions.IgnoreCase);
                text = Regex.Replace(text, @"```\s*", "");
                text = text.Trim();

                // Try to parse as JSON
                try
                {
                    using var doc = JsonDocument.Parse(text);
                    var rootEl = doc.RootElement;

                    var query = GetJsonString(rootEl, "query");
                    var type = GetJsonString(rootEl, "type") ?? "mixed";
                    var category = GetJsonString(rootEl, "category") ?? "general";
                    var terms = ExtractStringArray(rootEl, "keyTerms");

                    if (!string.IsNullOrWhiteSpace(query))
                    {
                        return new Context
                        {
                            Query = query,
                            Type = type,
                            Category = category,
                            KeyTerms = terms.ToList(),
                            ExtractedText = text
                        };
                    }
                }
                catch
                {
                    // Not JSON, treat as plain query
                    return new Context
                    {
                        Query = CleanQueryText(text),
                        Type = "mixed",
                        Category = "general",
                        ExtractedText = text
                    };
                }
            }
            catch (Exception ex)
            {
                Log($"Extraction Error: {ex.Message}");
            }
            return null;
        }

        private string? ExtractCleanText(JsonElement root)
        {
            try
            {
                var candidates = root.GetProperty("candidates");
                if (candidates.GetArrayLength() == 0) return null;

                return candidates[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString()?.Trim();
            }
            catch { return null; }
        }

        private string? ExtractRawText(JsonElement root)
        {
            try
            {
                var candidates = root.GetProperty("candidates");
                if (candidates.GetArrayLength() == 0) return null;

                return candidates[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();
            }
            catch { return null; }
        }

        private static string? GetJsonString(JsonElement el, string prop)
        {
            try
            {
                if (el.TryGetProperty(prop, out var propEl))
                {
                    return propEl.GetString();
                }
            }
            catch { }
            return null;
        }

        private static string[] ExtractStringArray(JsonElement el, string prop)
        {
            try
            {
                if (el.TryGetProperty(prop, out var propEl) && propEl.ValueKind == JsonValueKind.Array)
                {
                    var result = new System.Collections.Generic.List<string>();
                    foreach (var item in propEl.EnumerateArray())
                    {
                        var str = item.GetString();
                        if (!string.IsNullOrWhiteSpace(str))
                            result.Add(str);
                    }
                    return result.ToArray();
                }
            }
            catch { }
            return Array.Empty<string>();
        }

        private static string CleanQueryText(string text)
        {
            // Remove common prefixes
            text = Regex.Replace(text, @"^(Search Query|Query|Result|Search for):\s*", "", RegexOptions.IgnoreCase);
            
            // Remove quotes
            text = text.Replace("\"", "").Replace("'", "");
            
            // Remove extra whitespace
            text = Regex.Replace(text, @"\s+", " ").Trim();
            
            // Limit length
            if (text.Length > 100)
                text = text.Substring(0, 100);

            return text;
        }

        private static void Log(string message)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gemini_vision.log");
                File.AppendAllText(path, $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
            }
            catch { }
        }
    }
}
