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
[Route("api")]
public class StoryRoleCustomController : ControllerBase
{
    private readonly IStoryRoleCustomService _roleService;

    public StoryRoleCustomController(IStoryRoleCustomService roleService)
    {
        _roleService = roleService;
    }

    [HttpGet("story-custom/{storyCustomId}/roles")]
    [Authorize(Roles = "Parent,parent,Child,child")]
    public async Task<ActionResult<IEnumerable<StoryRoleCustomDto>>> GetRolesByStory(Guid storyCustomId)
    {
        try
        {
            return Ok(await _roleService.GetRolesByStoryAsync(storyCustomId));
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

    [HttpGet("story-role-custom/{id}")]
    [Authorize(Roles = "Parent,parent")]
    public async Task<ActionResult<StoryRoleCustomDto>> GetById(Guid id)
    {
        try
        {
            var role = await _roleService.GetByIdAsync(id);
            return role == null ? NotFound() : Ok(role);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpPost("story-custom/{storyCustomId}/role")]
    [Authorize(Roles = "Parent,parent")]
    public async Task<ActionResult<StoryRoleCustomDto>> CreateRole(Guid storyCustomId, [FromBody] CreateStoryRoleCustomDto dto)
    {
        try
        {
            var role = await _roleService.CreateRoleAsync(storyCustomId, dto);
            return CreatedAtAction(nameof(GetById), new { id = role.Id }, role);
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

    [HttpPut("story-role-custom/{id}")]
    [Authorize(Roles = "Parent,parent")]
    public async Task<IActionResult> UpdateRole(Guid id, [FromBody] UpdateStoryRoleCustomDto dto)
    {
        try
        {
            var ok = await _roleService.UpdateRoleAsync(id, dto);
            return ok ? Ok(new { message = "Cập nhật vai diễn tùy chỉnh thành công." }) : NotFound();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("story-role-custom/{id}")]
    [Authorize(Roles = "Parent,parent")]
    public async Task<IActionResult> DeleteRole(Guid id)
    {
        try
        {
            var ok = await _roleService.DeleteRoleAsync(id);
            return ok ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }
}
