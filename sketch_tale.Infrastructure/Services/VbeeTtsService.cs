using Microsoft.Extensions.Configuration;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Application.Services;
using sketch_tale.Domain.Enums;
using sketch_tale.Domain.Interfaces;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace sketch_tale.Infrastructure.Services;

public class VbeeTtsService : IVbeeTtsService
{
    private readonly HttpClient _httpClient;
    private readonly string _appId;
    private readonly string _token;
    private readonly string _defaultVoiceCode;
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IParentProfileRepository _parentProfileRepository;
    private readonly ICreditCostRepository _creditCostRepository;

    public VbeeTtsService(HttpClient httpClient, IConfiguration configuration, IAuthService authService, ICurrentUserService currentUserService, IParentProfileRepository parentProfileRepository, ICreditCostRepository creditCostRepository)
    {
        _httpClient = httpClient;
        _appId = configuration["Vbee:AppId"]
            ?? throw new ArgumentNullException("Chưa cấu hình Vbee:AppId");
        _token = configuration["Vbee:Token"]
            ?? throw new ArgumentNullException("Chưa cấu hình Vbee:Token");
        _defaultVoiceCode = configuration["Vbee:VoiceCode"]
            ?? throw new ArgumentNullException("Chưa cấu hình Vbee:VoiceCode");
        _authService = authService;
        _currentUserService = currentUserService;
        _parentProfileRepository = parentProfileRepository;
        _creditCostRepository = creditCostRepository;
    }

    public async Task<bool> IsParent()
    {
        var currentUserRole = await _authService.GetCurrentUserRoleAsync();

        if (string.Equals(currentUserRole, "parent", StringComparison.OrdinalIgnoreCase))
        {
            var userIdString = _currentUserService.UserId;
            var userId = Guid.Parse(userIdString!);

            var parent = await _parentProfileRepository.GetByIdAsync(userId);
            var creditAmount = await _creditCostRepository.GetCostByFeatureKey("GenAudioVbee");
            if (creditAmount == 0) throw new Exception("Mã tính năng trên ko tồn tại");
            if (parent != null)
            {
                parent.RemainingMonthlyCredit -= creditAmount;
            }
            
        }
        else return false;

        return true;
    }

    public async Task<byte[]> GenerateAudioAsync(string text, CancellationToken cancellationToken = default)
    {
        await IsParent();

        const string createUrl = "https://vbee.vn/api/v1/tts";

        var payload = new
        {
            app_id = _appId,
            response_type = "indirect",
            callback_url = "https://example.com/callback",
            input_text = text,
            voice_code = "hn_female_hermer_stor_48k - fhg",
            audio_type = "mp3",
            bitrate = 128,
            speed_rate = 0.9
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, createUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        using var createResponse = await _httpClient.SendAsync(request, cancellationToken);
        var createBody = await createResponse.Content.ReadAsStringAsync(cancellationToken);

        if (!createResponse.IsSuccessStatusCode)
        {
            throw new Exception($"Lỗi tạo yêu cầu Vbee TTS ({createResponse.StatusCode}): {createBody}");
        }

        using var createDoc = JsonDocument.Parse(createBody);
        var requestId = createDoc.RootElement
            .GetProperty("result")
            .GetProperty("request_id")
            .GetString()
            ?? throw new Exception("Vbee không trả về request_id.");

        var statusUrl = $"https://vbee.vn/api/v1/tts/{requestId}";
        string? audioLink = null;

        for (int i = 0; i < 30; i++)
        {
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);

            using var statusReq = new HttpRequestMessage(HttpMethod.Get, statusUrl);
            statusReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);

            using var statusResp = await _httpClient.SendAsync(statusReq, cancellationToken);
            if (!statusResp.IsSuccessStatusCode) continue;

            var statusBody = await statusResp.Content.ReadAsStringAsync(cancellationToken);
            using var statusDoc = JsonDocument.Parse(statusBody);
            var result = statusDoc.RootElement.GetProperty("result");
            var status = result.GetProperty("status").GetString();

            if (string.Equals(status, "SUCCESS", StringComparison.OrdinalIgnoreCase))
            {
                audioLink = result.GetProperty("audio_link").GetString();
                break;
            }

            if (string.Equals(status, "FAILURE", StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception($"Vbee xử lý audio thất bại: {statusBody}");
            }
        }

        if (string.IsNullOrEmpty(audioLink))
        {
            throw new TimeoutException("Hết thời gian chờ Vbee tạo audio.");
        }

        return await _httpClient.GetByteArrayAsync(audioLink, cancellationToken);
    }
}