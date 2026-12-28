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
[Route("api")]
public class StoryPageChoiceCustomController : ControllerBase
{
    private readonly IStoryPageChoiceCustomService _choiceService;

    public StoryPageChoiceCustomController(IStoryPageChoiceCustomService choiceService)
    {
        _choiceService = choiceService;
    }

    [HttpGet("story-pages-custom/{pageId}/choices")]
    public async Task<ActionResult<IEnumerable<StoryPageChoiceCustomDto>>> GetChoicesByPage(Guid pageId)
    {
        try
        {
            return Ok(await _choiceService.GetChoicesByPageAsync(pageId));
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

    [HttpGet("story-choices-custom/{id}")]
    public async Task<ActionResult<StoryPageChoiceCustomDto>> GetChoiceById(Guid id)
    {
        try
        {
            var choice = await _choiceService.GetChoiceByIdAsync(id);
            return choice == null ? NotFound() : Ok(choice);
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

    [HttpPost("story-pages-custom/{pageId}/choice")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<StoryPageChoiceCustomDto>> CreateChoice(
        Guid pageId,
        [FromForm] CreateStoryPageChoiceCustomDto dto,
        IFormFile? audioFile,
        IFormFile? iconFile)
    {
        try
        {
            var choice = await _choiceService.CreateChoiceAsync(pageId, dto, audioFile, iconFile);
            return CreatedAtAction(nameof(GetChoiceById), new { id = choice.Id }, choice);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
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

    [HttpPut("story-choices-custom/{id}")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateChoice(
        Guid id,
        [FromForm] UpdateStoryPageChoiceCustomDto dto,
        IFormFile? audioFile,
        IFormFile? iconFile)
    {
        try
        {
            var ok = await _choiceService.UpdateChoiceAsync(id, dto, audioFile, iconFile);
            return ok ? Ok(new { message = "Cập nhật lựa chọn tùy chỉnh thành công." }) : NotFound();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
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

    [HttpDelete("story-choices-custom/{id}")]
    public async Task<IActionResult> DeleteChoice(Guid id)
    {
        try
        {
            var ok = await _choiceService.DeleteChoiceAsync(id);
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
}
