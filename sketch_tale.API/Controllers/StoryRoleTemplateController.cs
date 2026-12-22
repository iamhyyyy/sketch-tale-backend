using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Services;

namespace sketch_tale.WebApi.Controllers;

[ApiController]
[Route("api")]
public class StoryRoleTemplateController : ControllerBase
{
    private readonly IStoryRoleTemplateService _storyRoleTemplateService;

    public StoryRoleTemplateController(IStoryRoleTemplateService storyRoleTemplateService)
    {
        _storyRoleTemplateService = storyRoleTemplateService;
    }

    //lấy active
    [HttpGet("story-template/{storyId}/roles")]
    public async Task<ActionResult<IEnumerable<StoryRoleTemplateDto>>> GetRolesByStory(Guid storyId)
    {
        var roles = await _storyRoleTemplateService.GetRolesByStoryAsync(storyId);
        return Ok(roles);
    }
    //lấy all
    [HttpGet("story-template/{storyId}/all-roles")]
    [Authorize(Roles = "ContentManager,content manager")]
    public async Task<ActionResult<IEnumerable<StoryRoleTemplateDto>>> GetAllRolesByStory(Guid storyId)
    {
        var roles = await _storyRoleTemplateService.GetAllRolesByStoryAsync(storyId);
        return Ok(roles);
    }

    [HttpGet("role/{id}")]
    public async Task<ActionResult<StoryRoleTemplateDto>> GetRoleById(Guid id)
    {
        var role = await _storyRoleTemplateService.GetRoleByIdAsync(id);
        if (role == null)
            return NotFound(new { message = $"Nhân vật với Id {id} không tồn tại." });

        return Ok(role);
    }

    [HttpPost("story-template/{storyId}/role")]
    [Authorize(Roles = "ContentManager,content manager")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<StoryRoleTemplateDto>> CreateRole(
        Guid storyId,
        [FromForm] CreateStoryRoleTemplateDto dto,
        IFormFile? file)
    {
        try
        {
            var role = await _storyRoleTemplateService.CreateRoleAsync(storyId, dto, file);
            return Ok(role);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("story-role/{id}")]
    [Authorize(Roles = "ContentManager,content manager")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateRole(
        Guid id,
        [FromForm] UpdateStoryRoleTemplateDto dto,
        IFormFile? file)
    {
        try
        {
            var success = await _storyRoleTemplateService.UpdateRoleAsync(id, dto, file);
            if (!success)
                return NotFound(new { message = $"Nhân vật với Id {id} không tồn tại." });

            return Ok(new { message = "Cập nhật nhân vật thành công." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "ContentManager,content manager")]
    [HttpDelete("story-role/{id}")]
    public async Task<IActionResult> DeleteRole(Guid id)
    {
        try
        {
            var success = await _storyRoleTemplateService.DeleteRoleAsync(id);
            if (!success)
                return NotFound(new { message = $"Nhân vật với Id {id} không tồn tại." });

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
