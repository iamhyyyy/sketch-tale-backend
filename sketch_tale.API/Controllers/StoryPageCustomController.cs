using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.API.Controllers;

[ApiController]
[Authorize(Roles = "Parent,parent")]
[Route("api/storypage-custom")]
public class StoryPageCustomController : ControllerBase
{
    private readonly IStoryPageCustomService _pageService;

    public StoryPageCustomController(IStoryPageCustomService pageService)
    {
        _pageService = pageService;
    }

    [HttpGet("pages/{storyCustomId}")]
    public async Task<ActionResult<IEnumerable<StoryPageCustomDto>>> GetPagesByStory(Guid storyCustomId)
    {
        try
        {
            return Ok(await _pageService.GetPagesByStoryAsync(storyCustomId));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("page/{id}")]
    public async Task<ActionResult<StoryPageCustomDto>> GetPageById(Guid id)
    {
        try
        {
            var page = await _pageService.GetPageByIdAsync(id);
            return page == null ? NotFound() : Ok(page);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpPost("{storyCustomId}/page")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<StoryPageCustomDto>> CreatePage(
        Guid storyCustomId,
        [FromForm] CreateStoryPageCustomDto dto,
        IFormFile? backgroundFile,
        IFormFile? audioFile,
        IFormFile? choicePromptAudioFile)
    {
        try
        {
            var page = await _pageService.CreatePageAsync(storyCustomId, dto, backgroundFile, audioFile, choicePromptAudioFile);
            return CreatedAtAction(nameof(GetPageById), new { id = page.Id }, page);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdatePage(
        Guid id,
        [FromForm] UpdateStoryPageCustomDto dto,
        IFormFile? backgroundFile,
        IFormFile? audioFile,
        IFormFile? choicePromptAudioFile)
    {
        try
        {
            var ok = await _pageService.UpdatePageAsync(id, dto, backgroundFile, audioFile, choicePromptAudioFile);
            return ok ? Ok(new { message = "Cập nhật trang truyện tùy chỉnh thành công." }) : NotFound();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("story-pages/{id}")]
    public async Task<IActionResult> DeletePage(Guid id)
    {
        try
        {
            var ok = await _pageService.DeletePageAsync(id);
            return ok ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("{storyCustomId}/reorder-pages")]
    public async Task<IActionResult> ReorderPages(Guid storyCustomId, [FromBody] ReorderCustomPagesDto dto)
    {
        try
        {
            await _pageService.ReorderPagesAsync(storyCustomId, dto);
            return Ok(new { message = "Sắp xếp lại thứ tự trang thành công." });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
