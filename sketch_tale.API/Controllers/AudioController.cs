using Microsoft.AspNetCore.Mvc;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Services;

namespace sketch_tale.WebApi.Controllers;

[ApiController]
[Route("api/audio")]
public class AudioController : ControllerBase
{
    private readonly ITtsService _ttsService;

    public AudioController(ITtsService ttsService)
    {
        _ttsService = ttsService;
    }

    [HttpPost("gen-from-text")]
    public async Task<IActionResult> GeneratePreview([FromBody] string text, CancellationToken ct)
    {
        var audioBytes = await _ttsService.GenerateAudioAsync(text, ct);
        return File(audioBytes, "audio/mpeg", "truyen.mp3");
    }
}
