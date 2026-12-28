using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Services;
using System.Text;
using System.Text.Json;

namespace sketch_tale.Infrastructure.Services
{
    public class GeminiAiCharacterService : IAiCharacterService
    {
        private readonly HttpClient _httpClient;
        private readonly ICloudinaryService _cloudinary;
        private readonly IBackgroundRemovalService _backgroundRemovalService;
        private readonly string _apiKey;
        private readonly string _visionModel;
        private readonly string _imageModel;

        public GeminiAiCharacterService(
            HttpClient httpClient,
            IConfiguration configuration,
            ICloudinaryService cloudinary,
            IBackgroundRemovalService backgroundRemovalService)
        {
            _httpClient = httpClient;
            _cloudinary = cloudinary;
            _backgroundRemovalService = backgroundRemovalService;
            _apiKey = configuration["GeminiSettings:ApiKey"] ?? throw new InvalidOperationException(
                "Gemini API Key chưa được cấu hình."
            );
            _visionModel = configuration["GeminiSettings:VisionModel"] ?? "gemini-2.5-flash-lite";
            _imageModel = configuration["GeminiSettings:ImageGenerationModel"] ?? "gemini-2.5-flash-image";
        }

        public async Task<AiAnalyzeResultDto> AnalyzeImageAsync(string imageUrl, IReadOnlyCollection<AiAllowedCharTypeDto> allowedCharTypes)
        {
            var image = await GetBase64FromUrlAsync(imageUrl);
            var charTypesJson = JsonSerializer.Serialize(
                allowedCharTypes.Select(c => new { id = c.Id, nameEn = c.NameEn })
            );

            var analysisPrompt =
                $$"""
                You are an AI classification and visual description assistant for Sketch Tale, a children's drawing application.

                YOUR MAIN TASK:
                1. Analyze the child's drawing to detect EVERY distinct identifiable CHARACTER in the image (e.g., if the child drew 2 or 3 characters such as a rabbit and a bear, detect ALL of them separately).
                2. For EACH detected character, generate an isolated visual description ("prompt"), visual tags ("detectedTags"), a short spatial/visual label ("label", e.g., "character on the left"), and up to 3 most related CharType IDs from ALLOWED CHARACTER TYPES.
                3. Also populate top-level "prompt", "suggestedCharTypeIds", and "detectedTags" using the primary (first) detected character for backward compatibility.

                ALLOWED CHARACTER TYPES:
                {{charTypesJson}}

                LOGIC RULES:

                CASE 1: AT LEAST ONE CHARACTER IS RECOGNIZABLE (isRecognized = true)
                - "detectedCharacters": Return an array containing EVERY distinct character found in the drawing (characterIndex = 1, 2, 3...).
                - For each character's "prompt": Describe ONLY that specific hand-drawn character clearly (its visual appearance, colors, patterns, pose, clothing/accessories, body features, and position in the drawing so the image generator knows which character to isolate).
                  IMPORTANT FOR "prompt": Do NOT assert or declare a specific animal species/entity identity (avoid stating "A dog" or "A cat"). Describe it neutrally as "A cute character/creature with [visual features]...".
                - "suggestedCharTypeIds": Select up to 3 most related CharType IDs from ALLOWED CHARACTER TYPES for that specific character.
                - "detectedTags": Extract short descriptive English tags focusing EXCLUSIVELY on that specific character's visual attributes (colors, body parts, posture, accessories).

                CASE 2: THE DRAWING IS UNCLEAR OR UNRECOGNIZABLE (isRecognized = false)
                - Set "prompt" to null, "detectedTags" to null, "detectedCharacters" to [].
                - Based on visible visual features, suggest up to 3 closest matching CharType IDs in "suggestedCharTypeIds".

                CRITICAL CONSTRAINTS:
                1. STRICT CONSTRAINT FOR "detectedTags":
                   - MUST ONLY contain visual attributes, colors, patterns, and physical body parts (e.g., "orange fur", "yellow body", "white belly", "long ears", "short tail", "sharp claws", "big round eyes", "four legs", "fluffy", "curly horns", "wearing cape", "smiling face").
                   - NEVER include animal species, entity names, or character types (e.g., ABSOLUTELY DO NOT output "dog", "cat", "tiger", "crocodile", "alligator", "dolphin", "whale", "human", "boy", "girl", "robot", "dragon", "bird", "rabbit", "bear", etc.).
                   - Any species or entity name in "detectedTags" will cause fatal prompt contradictions during image generation.
                2. Only return exact IDs that exist in ALLOWED CHARACTER TYPES (maximum 3 IDs).
                3. Never make up or hallucinate IDs.
                4. Follow the JSON output schema strictly.
                """;

            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new object[]
                        {
                            new { text = analysisPrompt },
                            new
                            {
                                inlineData = new
                                {
                                    mimeType = image.MimeType,
                                    data = image.Base64
                                }
                            }
                        }
                    }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json",
                    responseSchema = new
                    {
                        type = "OBJECT",
                        properties = new
                        {
                            isRecognized = new { type = "BOOLEAN" },
                            prompt = new { type = "STRING", nullable = true },
                            suggestedCharTypeIds = new
                            {
                                type = "ARRAY",
                                items = new { type = "STRING" }
                            },
                            detectedTags = new
                            {
                                type = "ARRAY",
                                nullable = true,
                                items = new { type = "STRING" }
                            },
                            detectedCharacters = new
                            {
                                type = "ARRAY",
                                items = new
                                {
                                    type = "OBJECT",
                                    properties = new
                                    {
                                        characterIndex = new { type = "INTEGER" },
                                        label = new { type = "STRING", nullable = true },
                                        prompt = new { type = "STRING", nullable = true },
                                        suggestedCharTypeIds = new
                                        {
                                            type = "ARRAY",
                                            items = new { type = "STRING" }
                                        },
                                        detectedTags = new
                                        {
                                            type = "ARRAY",
                                            nullable = true,
                                            items = new { type = "STRING" }
                                        }
                                    },
                                    required = new[] { "characterIndex", "prompt", "suggestedCharTypeIds", "detectedTags" }
                                }
                            }
                        },
                        required = new[] { "isRecognized", "prompt", "suggestedCharTypeIds", "detectedTags", "detectedCharacters" }
                    }
                }
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            // string apiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";
            string apiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/{_visionModel}:generateContent";

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, apiUrl);

            httpRequest.Headers.Add("x-goog-api-key", _apiKey);
            httpRequest.Content = content;

            using var response = await _httpClient.SendAsync(httpRequest);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Gemini API lỗi: {(int)response.StatusCode} - {responseString}"
                );
            }
            using var document = JsonDocument.Parse(responseString);

            var root = document.RootElement;

            if (!root.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                var blockReason = "Không xác định";

                if (root.TryGetProperty("promptFeedback", out var feedback) &&
                    feedback.TryGetProperty("blockReason", out var reason))
                {
                    blockReason = reason.GetString() ?? blockReason;
                }

                throw new InvalidOperationException(
                    $"Gemini không trả về kết quả. Block reason: {blockReason}"
                );
            }

            var candidate = candidates[0];

            var finishReason = "Không xác định";

            if (candidate.TryGetProperty("finishReason", out var finish))
            {
                finishReason = finish.GetString() ?? finishReason;
            }
            if (finishReason != "STOP")
            {
                throw new InvalidOperationException(
                    $"Gemini không hoàn thành kết quả. FinishReason: {finishReason}"
                );
            }
            if (!candidate.TryGetProperty("content", out var candidateContent) ||
                !candidateContent.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException(
                    "Gemini không trả về content hoặc parts hợp lệ."
                );
            }
            var textParts = new List<string>();

            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var textElement) &&
                    textElement.ValueKind == JsonValueKind.String)
                {
                    var text = textElement.GetString();

                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        textParts.Add(text);
                    }
                }
            }
            var jsonText = string.Join("\n", textParts);

            if (string.IsNullOrWhiteSpace(jsonText))
            {
                throw new InvalidOperationException(
                    "Gemini trả về nội dung rỗng."
                );
            }
            AiAnalyzeResultDto? result;
            try
            {
                result = JsonSerializer.Deserialize<AiAnalyzeResultDto>(
                    jsonText,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }
                );
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException(
                    $"JSON Gemini trả về không đúng cấu trúc AiAnalyzeResult: {jsonText}",
                    ex
                );
            }
            if (result != null)
            {
                result.DetectedCharacters ??= new List<AiDetectedCharacterDto>();

                if (result.IsRecognized && result.DetectedCharacters.Count > 0 && string.IsNullOrWhiteSpace(result.Prompt))
                {
                    var primary = result.DetectedCharacters[0];
                    result.Prompt = primary.Prompt;
                    result.DetectedTags = primary.DetectedTags;
                    result.SuggestedCharTypeIds = primary.SuggestedCharTypeIds;
                }
            }

            return result ?? new AiAnalyzeResultDto
            {
                IsRecognized = false
            };
        }

        public async Task<string> GenerateImageAsync(string finalPrompt, string originalImageUrl)
        {
            var originalImage = await GetBase64FromUrlAsync(originalImageUrl);

            // Bổ sung chỉ thị loại bỏ viền giấy, mặt bàn, nét vẽ thừa từ tranh chụp của bé
            var instructionPrompt = $"{finalPrompt} CRITICAL: Redraw ONLY the single main character from the sketch. Ignore paper edges, desk/table surface, and stray background scribbles. Generate ONLY the clean, isolated character on a solid pure flat white background.";

            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new object[]
                        {
                            new { text = instructionPrompt },
                            new
                            {
                                inlineData = new
                                {
                                    mimeType = originalImage.MimeType,
                                    data = originalImage.Base64
                                }
                            }
                        }
                    }
                },
                generationConfig = new
                {
                    responseModalities = new[] { "TEXT", "IMAGE" }
                }
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            string apiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/{_imageModel}:generateContent";

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, apiUrl);
            httpRequest.Headers.Add("x-goog-api-key", _apiKey);
            httpRequest.Content = content;

            using var response = await _httpClient.SendAsync(httpRequest);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                // Nếu tài khoản Gemini đang ở gói Free Tier (bị giới hạn 429/403/404 khi gọi model tạo ảnh),
                // tự động chuyển sang cơ chế Fallback sinh ảnh miễn phí (Pollinations Flux) rồi upload lên Cloudinary
                if (statusCode == 404 || statusCode == 429 || statusCode == 403 || statusCode == 400)
                {
                    return await GenerateImageFallbackAsync(finalPrompt);
                }

                throw new HttpRequestException(
                    $"Gemini Image Generation API lỗi: {statusCode} - {responseString}"
                );
            }

            using var document = JsonDocument.Parse(responseString);
            var root = document.RootElement;

            if (!root.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                var blockReason = "Không xác định";
                if (root.TryGetProperty("promptFeedback", out var feedback) &&
                    feedback.TryGetProperty("blockReason", out var reason))
                {
                    blockReason = reason.GetString() ?? blockReason;
                }

                throw new InvalidOperationException(
                    $"Gemini không trả về ảnh nhân vật. Block reason: {blockReason}"
                );
            }

            var candidate = candidates[0];
            if (!candidate.TryGetProperty("content", out var candidateContent) ||
                !candidateContent.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException(
                    "Gemini không trả về dữ liệu content/parts cho ảnh nhân vật."
                );
            }

            string? generatedBase64 = null;
            string generatedMimeType = "image/png";

            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("inlineData", out var inlineData) &&
                    inlineData.ValueKind == JsonValueKind.Object)
                {
                    if (inlineData.TryGetProperty("data", out var dataElement) &&
                        dataElement.ValueKind == JsonValueKind.String)
                    {
                        generatedBase64 = dataElement.GetString();
                    }

                    if (inlineData.TryGetProperty("mimeType", out var mimeElement) &&
                        mimeElement.ValueKind == JsonValueKind.String &&
                        !string.IsNullOrWhiteSpace(mimeElement.GetString()))
                    {
                        generatedMimeType = mimeElement.GetString()!;
                    }

                    if (!string.IsNullOrWhiteSpace(generatedBase64))
                    {
                        break;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(generatedBase64))
            {
                throw new InvalidOperationException(
                    "Gemini không trả về dữ liệu hình ảnh (inlineData) trong phản hồi."
                );
            }

            var imageBytes = Convert.FromBase64String(generatedBase64);
            return await UploadBytesToCloudinaryAsync(imageBytes, generatedMimeType);
        }

        private async Task<string> GenerateImageFallbackAsync(string finalPrompt)
        {
            var encodedPrompt = Uri.EscapeDataString(finalPrompt);
            var seed = Random.Shared.Next(1, 999999);
            var fallbackUrl = $"https://image.pollinations.ai/prompt/{encodedPrompt}?width=768&height=768&seed={seed}&nologo=true&model=flux";

            using var fallbackResponse = await _httpClient.GetAsync(fallbackUrl);
            fallbackResponse.EnsureSuccessStatusCode();

            var imageBytes = await fallbackResponse.Content.ReadAsByteArrayAsync();
            if (imageBytes.Length == 0)
            {
                throw new InvalidOperationException("Không thể sinh ảnh nhân vật từ dịch vụ AI.");
            }

            var mimeType = fallbackResponse.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
            return await UploadBytesToCloudinaryAsync(imageBytes, mimeType);
        }

        private async Task<string> UploadBytesToCloudinaryAsync(byte[] imageBytes, string mimeType)
        {
            byte[] processedBytes = imageBytes;
            string finalMimeType = mimeType;
            string extension = mimeType.Contains("jpeg", StringComparison.OrdinalIgnoreCase) ? ".jpg"
                : mimeType.Contains("webp", StringComparison.OrdinalIgnoreCase) ? ".webp"
                : ".png";

            try
            {
                // Tách phông nền nhân vật qua ClearBackdrop để tạo ảnh PNG trong suốt
                var noBgBytes = await _backgroundRemovalService.RemoveBackgroundAsync(imageBytes);
                if (noBgBytes != null && noBgBytes.Length > 0)
                {
                    processedBytes = noBgBytes;
                    finalMimeType = "image/png";
                    extension = ".png";
                }
            }
            catch
            {
                // Fallback an toàn: giữ nguyên ảnh gốc nếu dịch vụ tách nền gặp sự cố
            }

            var fileName = $"character_{Guid.NewGuid():N}{extension}";

            await using var memoryStream = new MemoryStream(processedBytes);
            var formFile = new FormFile(memoryStream, 0, processedBytes.Length, "File", fileName)
            {
                Headers = new HeaderDictionary(),
                ContentType = finalMimeType
            };

            return await _cloudinary.UploadImageAsync(formFile, "CharacterGenerated");
        }

        private async Task<(string Base64, string MimeType)> GetBase64FromUrlAsync(string url)
        {
            using var response = await _httpClient.GetAsync(url);

            response.EnsureSuccessStatusCode();

            var mimeType = response.Content.Headers.ContentType?.MediaType;

            var supportedTypes = new[]{"image/jpeg","image/png","image/webp","image/heic","image/heif"};

            if (string.IsNullOrWhiteSpace(mimeType) ||
                !supportedTypes.Contains(
                    mimeType,
                    StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Định dạng ảnh không được hỗ trợ: {mimeType}"
                );
            }

            var imageBytes = await response.Content.ReadAsByteArrayAsync();

            if (imageBytes.Length == 0)
            {
                throw new InvalidOperationException("Ảnh tải về bị rỗng.");
            }

            return (
                Convert.ToBase64String(imageBytes),
                mimeType
            );
        }
    }
}