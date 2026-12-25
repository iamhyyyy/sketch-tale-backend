using Microsoft.Extensions.Configuration;
using sketch_tale.Application.Interfaces.Services;
using System.Security;
using System.Text;

namespace sketch_tale.Infrastructure.Services;

public class AzureTtsService : IAzureTtsService
{
    private readonly HttpClient _httpClient;
    private readonly string _speechKey;
    private readonly string _speechRegion;

    public AzureTtsService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _speechKey = configuration["AzureSpeech:Key"] ?? string.Empty;
        _speechRegion = configuration["AzureSpeech:Region"] ?? string.Empty;
    }

    public async Task<byte[]> GenerateAudioAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_speechKey) || string.IsNullOrWhiteSpace(_speechRegion))
        {
            throw new InvalidOperationException("Chưa cấu hình AzureSpeech:Key hoặc AzureSpeech:Region.");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Nội dung văn bản để tạo giọng nói không được để trống.");
        }

        var endpoint = $"https://{_speechRegion}.tts.speech.microsoft.com/cognitiveservices/v1";

        // Escape ký tự đặc biệt để không bị lỗi định dạng XML/SSML
        var safeText = SecurityElement.Escape(text);

        safeText = safeText
            .Replace(".", ".<break time='350ms'/>")
            .Replace("!", "!<break time='350ms'/>")
            .Replace("?", "?<break time='350ms'/>")
            .Replace(",", ",<break time='180ms'/>");

        var ssml = $"""
            <speak version='1.0' xml:lang='vi-VN'>
                <voice xml:lang='vi-VN' name='vi-VN-HoaiMyNeural'>
                    <prosody rate='-10%' pitch='+2%'>
                        {safeText}
                    </prosody>
                </voice>
            </speak>
            """;

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Add("Ocp-Apim-Subscription-Key", _speechKey);
        request.Headers.Add("X-Microsoft-OutputFormat", "audio-16khz-128kbitrate-mono-mp3");
        request.Headers.Add("User-Agent", "MyKidsComicWeb");
        request.Content = new StringContent(ssml, Encoding.UTF8, "application/ssml+xml");

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new Exception($"Lỗi Azure TTS ({response.StatusCode}): {error}");
        }

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }
}
