using Microsoft.Extensions.Logging;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Services;

namespace sketch_tale.Application.Helpers;

/// <summary>
/// Sinh giọng đọc Text-to-Speech (TTS) và upload lên Cloudinary; tự động fallback về null nếu TTS/upload lỗi.
/// </summary>
public static class TtsAudioHelper
{
    public static async Task<string?> TryGenerateAndUploadAsync(
        IAzureTtsService? ttsService,
        ICloudinaryService? cloudinaryService,
        string? text,
        string filePrefix,
        string folder,
        ILogger? logger = null)
    {
        if (ttsService == null || cloudinaryService == null || string.IsNullOrWhiteSpace(text))
            return null;

        try
        {
            var audioBytes = await ttsService.GenerateAudioAsync(text.Trim());
            if (audioBytes == null || audioBytes.Length == 0)
                return null;

            var fileName = $"{filePrefix}_{Guid.NewGuid():N}.mp3";
            return await cloudinaryService.UploadAudioAsync(audioBytes, fileName, folder);
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "Tự động tạo audio TTS thất bại cho {FilePrefix}; fallback về null.", filePrefix);
            return null;
        }
    }
}
