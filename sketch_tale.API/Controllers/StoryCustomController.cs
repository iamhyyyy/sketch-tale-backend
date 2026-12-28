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
[Authorize]
[Route("api/story-custom")]
public class StoryCustomController : ControllerBase
{
    private readonly IStoryCustomService _storyCustomService;

    public StoryCustomController(IStoryCustomService storyCustomService)
    {
        _storyCustomService = storyCustomService;
    }

    [HttpGet("my-stories")]
    [Authorize(Roles = "Parent,parent")]
    public async Task<ActionResult<IEnumerable<StoryCustomDto>>> GetMyCustomStories()
    {
        try
        {
            var result = await _storyCustomService.GetMyCustomStoriesAsync();
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpGet("child-profiles/{childProfileId}/stories")]
    [Authorize(Roles = "Parent,parent,Child,child")]
    public async Task<ActionResult<IEnumerable<StoryCustomDto>>> GetPublishedForChild(Guid childProfileId)
    {
        try
        {
            var result = await _storyCustomService.GetPublishedCustomStoriesForChildAsync(childProfileId);
            return Ok(result);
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

    [HttpGet("{id}")]
    [Authorize(Roles = "Parent,parent,Child,child")]
    public async Task<ActionResult<StoryCustomDto>> GetById(Guid id)
    {
        try
        {
            var story = await _storyCustomService.GetByIdAsync(id);
            return Ok(story);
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

    /// <summary>
    /// Clone một StoryTemplate có sẵn thành bản nháp StoryCustom để Parent chỉnh sửa.
    /// </summary>
    [HttpPost("clone-from-template")]
    [Authorize(Roles = "Parent,parent")]
    public async Task<ActionResult<StoryCustomDto>> CloneFromTemplate([FromBody] CloneStoryTemplateToCustomDto dto)
    {
        try
        {
            var story = await _storyCustomService.CloneFromTemplateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = story.Id }, story);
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
    [Authorize(Roles = "Parent,parent")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateStoryCustomDto dto)
    {
        try
        {
            var updated = await _storyCustomService.UpdateAsync(id, dto);
            return updated ? Ok(new { message = "Cập nhật truyện tùy chỉnh thành công." }) : NotFound();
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

    [HttpDelete("{id}")]
    [Authorize(Roles = "Parent,parent")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var deleted = await _storyCustomService.DeleteAsync(id);
            return deleted ? NoContent() : NotFound();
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

    /// <summary>
    /// Xuất bản StoryCustom cho con của Parent (trừ credit, kiểm tra đồ thị + quiz/vocab các trang đã sửa, yêu cầu AcceptResponsibility = true).
    /// </summary>
    [HttpPost("{id}/publish")]
    [Authorize(Roles = "Parent,parent")]
    public async Task<ActionResult<StoryCustomDto>> Publish(Guid id, [FromBody] PublishStoryCustomDto dto)
    {
        try
        {
            var result = await _storyCustomService.PublishAsync(id, dto);
            return Ok(result);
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

    [HttpPost("{id}/unpublish")]
    [Authorize(Roles = "Parent,parent")]
    public async Task<IActionResult> Unpublish(Guid id)
    {
        try
        {
            await _storyCustomService.UnpublishAsync(id);
            return Ok(new { message = "Đã chuyển truyện tùy chỉnh về trạng thái nháp." });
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
