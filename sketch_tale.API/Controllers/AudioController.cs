using Microsoft.AspNetCore.Mvc;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Infrastructure.Services;
using static System.Net.Mime.MediaTypeNames;

namespace sketch_tale.WebApi.Controllers;

[ApiController]
[Route("api/audio")]
public class AudioController : ControllerBase
{
    private readonly IAzureTtsService _azureTts;
    //private readonly IVbeeTtsService _vbeeTts;

    //public AudioController(IAzureTtsService azureTts, IVbeeTtsService vbeeTts)
    public AudioController(IAzureTtsService azureTts)
    {
        _azureTts = azureTts;
        //_vbeeTts = vbeeTts;
    }


    [HttpPost("azure")]
    public async Task<IActionResult> GeneratePreview([FromBody] string text, CancellationToken ct)
    {
        var audioBytes = await _azureTts.GenerateAudioAsync(text, ct);
        return File(audioBytes, "audio/mpeg", "azure-story.mp3");
    }


    //[HttpPost("vbee")]
    //public async Task<IActionResult> GenerateWithVbee([FromBody] string text, CancellationToken ct)
    //{
    //    var audioBytes = await _vbeeTts.GenerateAudioAsync(text, ct);
    //    return File(audioBytes, "audio/mpeg", "vbee-story.mp3");
    //}
}
