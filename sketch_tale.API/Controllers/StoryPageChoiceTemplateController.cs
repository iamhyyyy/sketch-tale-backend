using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Services;

namespace sketch_tale.WebApi.Controllers;

[ApiController]
[Route("api")]
public class StoryPageChoiceTemplateController : ControllerBase
{
    private readonly IStoryPageChoiceTemplateService _choiceService;

    public StoryPageChoiceTemplateController(IStoryPageChoiceTemplateService choiceService)
    {
        _choiceService = choiceService;
    }

    [HttpGet("story-pages/{pageId}/choices")]
    public async Task<ActionResult<IEnumerable<StoryPageChoiceTemplateDto>>> GetChoicesByPage(Guid pageId)
    {
        try
        {
            var choices = await _choiceService.GetChoicesByPageAsync(pageId);
            return Ok(choices);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("story-choices/{id}")]
    public async Task<ActionResult<StoryPageChoiceTemplateDto>> GetChoiceById(Guid id)
    {
        var choice = await _choiceService.GetChoiceByIdAsync(id);
        if (choice == null)
            return NotFound(new { message = $"Lựa chọn với Id {id} không tồn tại." });

        return Ok(choice);
    }

    [HttpPost("story-pages/{pageId}/choice")]
    [Authorize(Roles = "ContentManager,content manager")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<StoryPageChoiceTemplateDto>> CreateChoice(
        Guid pageId,
        [FromForm] CreateStoryPageChoiceTemplateDto dto,
        IFormFile? audioFile,
        IFormFile? iconFile)
    {
        try
        {
            var audio = audioFile ?? (Request.HasFormContentType ? Request.Form.Files["audio"] : null);
            var icon = iconFile ?? (Request.HasFormContentType ? Request.Form.Files["icon"] : null);
            var choice = await _choiceService.CreateChoiceAsync(pageId, dto, audio, icon);
            return CreatedAtAction(nameof(GetChoiceById), new { id = choice.Id }, choice);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("story-choices/{id}")]
    [Authorize(Roles = "ContentManager,content manager")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateChoice(
        Guid id,
        [FromForm] UpdateStoryPageChoiceTemplateDto dto,
        IFormFile? audioFile,
        IFormFile? iconFile)
    {
        try
        {
            var audio = audioFile ?? (Request.HasFormContentType ? Request.Form.Files["audio"] : null);
            var icon = iconFile ?? (Request.HasFormContentType ? Request.Form.Files["icon"] : null);
            var success = await _choiceService.UpdateChoiceAsync(id, dto, audio, icon);
            if (!success)
                return NotFound(new { message = $"Lựa chọn với Id {id} không tồn tại." });

            return Ok(new { message = "Cập nhật lựa chọn thành công." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("story-choices/{id}")]
    [Authorize(Roles = "ContentManager,content manager")]
    public async Task<IActionResult> DeleteChoice(Guid id)
    {
        try
        {
            var success = await _choiceService.DeleteChoiceAsync(id);
            if (!success)
                return NotFound(new { message = $"Lựa chọn với Id {id} không tồn tại." });

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("storypage-template/{storyId}/graph")]
    [Authorize(Roles = "ContentManager,content manager")]
    public async Task<ActionResult<StoryGraphDto>> GetStoryGraph(Guid storyId)
    {
        try
        {
            var graph = await _choiceService.GetStoryGraphAsync(storyId);
            return Ok(graph);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
