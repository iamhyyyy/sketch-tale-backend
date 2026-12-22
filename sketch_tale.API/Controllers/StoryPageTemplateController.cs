using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Services;

namespace sketch_tale.WebApi.Controllers;

[ApiController]
[Route("api/storypage-template")]

public class StoryPageTemplateController : ControllerBase
{
    private readonly IStoryPageTemplateService _storyPageTemplateService;

    public StoryPageTemplateController(IStoryPageTemplateService storyPageTemplateService)
    {
        _storyPageTemplateService = storyPageTemplateService;
    }

    [HttpGet("pages/{storyId}")]
    public async Task<ActionResult<IEnumerable<StoryPageTemplateDto>>> GetPagesByStory(Guid storyId)
    {
        var pages = await _storyPageTemplateService.GetPagesByStoryAsync(storyId);
        return Ok(pages);
    }

    [HttpGet("page/{id}")]
    public async Task<ActionResult<StoryPageTemplateDto>> GetPageById(Guid id)
    {
        var page = await _storyPageTemplateService.GetPageByIdAsync(id);
        if (page == null)
            return NotFound(new { message = $"Trang với Id {id} không tồn tại." });
        return Ok(page);
    }

    [HttpGet("all-pages/{storyId}")]
    [Authorize(Roles = "ContentManager,content manager")]
    public async Task<ActionResult<IEnumerable<StoryPageTemplateDto>>> GetAllPagesByStory(Guid storyId)
    {
        var pages = await _storyPageTemplateService.GetAllPagesByStoryAsync(storyId);
        return Ok(pages);
    }

    [HttpPost("{storyId}/page")]
    [Authorize(Roles = "ContentManager,content manager")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<StoryPageTemplateDto>> CreatePage(
        Guid storyId, 
        [FromForm] CreateStoryPageTemplateDto dto, 
        IFormFile? file,
        IFormFile? audioFile,
        IFormFile? choicePromptAudioFile)
    {
        try
        {
            var background = file ?? (Request.HasFormContentType ? Request.Form.Files["imageFile"] : null);
            var audio = audioFile ?? (Request.HasFormContentType ? Request.Form.Files["audio"] : null);
            var choicePromptAudio = choicePromptAudioFile ?? (Request.HasFormContentType ? Request.Form.Files["choicePromptAudio"] : null);
            var page = await _storyPageTemplateService.CreatePageAsync(storyId, dto, background, audio, choicePromptAudio);
            return Ok(page);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "ContentManager,content manager")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Update(
        Guid id, 
        [FromForm] UpdateStoryPageTemplateDto dto, 
        IFormFile? file,
        IFormFile? audioFile,
        IFormFile? choicePromptAudioFile)
    {
        try
        {
            var background = file ?? (Request.HasFormContentType ? Request.Form.Files["imageFile"] : null);
            var audio = audioFile ?? (Request.HasFormContentType ? Request.Form.Files["audio"] : null);
            var choicePromptAudio = choicePromptAudioFile ?? (Request.HasFormContentType ? Request.Form.Files["choicePromptAudio"] : null);
            var success = await _storyPageTemplateService.UpdatePageAsync(id, dto, background, audio, choicePromptAudio);
            if (!success)
                return NotFound(new { message = $"Trang với Id {id} không tồn tại." });

            return Ok(new { message = "Cập nhật trang thành công." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("story-pages/{id}")]
    [Authorize(Roles = "ContentManager,content manager")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var success = await _storyPageTemplateService.DeletePageAsync(id);
            if (!success)
                return NotFound(new { message = $"Trang với Id {id} không tồn tại." });

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{storyId}/reorder-pages")]
    [Authorize(Roles = "ContentManager,content manager")]
    public async Task<IActionResult> ReorderPages(Guid storyId, [FromBody] ReorderStoryPagesDto dto)
    {
        try
        {
            var success = await _storyPageTemplateService.ReorderPagesAsync(storyId, dto);
            if (!success)
                return NotFound(new { message = "Không tìm thấy trang nào để sắp xếp." });

            return Ok(new { message = "Cập nhật thứ tự các trang thành công." });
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
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
