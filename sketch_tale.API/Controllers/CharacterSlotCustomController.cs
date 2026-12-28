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
public class CharacterSlotCustomController : ControllerBase
{
    private readonly ICharacterSlotCustomService _slotService;

    public CharacterSlotCustomController(ICharacterSlotCustomService slotService)
    {
        _slotService = slotService;
    }

    [HttpGet("story-pages-custom/{pageId}/slots")]
    public async Task<ActionResult<IEnumerable<CharacterSlotCustomDto>>> GetSlotsByPage(Guid pageId)
    {
        try
        {
            return Ok(await _slotService.GetSlotsByPageAsync(pageId));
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

    [HttpPost("story-pages-custom/{pageId}/slot")]
    public async Task<ActionResult<CharacterSlotCustomDto>> CreateSlot(Guid pageId, [FromBody] CreateCharacterSlotCustomDto dto)
    {
        try
        {
            return Ok(await _slotService.CreateSlotAsync(pageId, dto));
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

    [HttpPut("story-slots-custom/{id}")]
    public async Task<IActionResult> UpdateSlot(Guid id, [FromBody] UpdateCharacterSlotCustomDto dto)
    {
        try
        {
            var ok = await _slotService.UpdateSlotAsync(id, dto);
            return ok ? Ok(new { message = "Cập nhật vị trí nhân vật tùy chỉnh thành công." }) : NotFound();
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

    [HttpDelete("story-slots-custom/{id}")]
    public async Task<IActionResult> DeleteSlot(Guid id)
    {
        try
        {
            var ok = await _slotService.DeleteSlotAsync(id);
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
