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
public class VocabularyCustomController : ControllerBase
{
    private readonly IVocabularyCustomService _vocabService;

    public VocabularyCustomController(IVocabularyCustomService vocabService)
    {
        _vocabService = vocabService;
    }

    [HttpGet("story-pages-custom/{pageId}/vocabularies")]
    public async Task<ActionResult<IEnumerable<VocabularyCustomDto>>> GetVocabsByPage(Guid pageId)
    {
        try
        {
            return Ok(await _vocabService.GetVocabsByPageAsync(pageId));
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

    [HttpGet("story-vocabulary-custom/{id}")]
    public async Task<ActionResult<VocabularyCustomDto>> GetById(Guid id)
    {
        try
        {
            var vocab = await _vocabService.GetByIdAsync(id);
            return vocab == null ? NotFound() : Ok(vocab);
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

    [HttpPost("story-pages-custom/{pageId}/vocabularies")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<VocabularyCustomDto>> Create(
        Guid pageId,
        [FromForm] CreateVocabularyCustomDto dto,
        IFormFile? audioViFile,
        IFormFile? audioEnFile)
    {
        try
        {
            var vocab = await _vocabService.CreateAsync(pageId, dto, audioViFile, audioEnFile);
            return CreatedAtAction(nameof(GetById), new { id = vocab.Id }, vocab);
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

    [HttpPut("story-vocabulary-custom/{id}")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromForm] UpdateVocabularyCustomDto dto,
        IFormFile? audioViFile,
        IFormFile? audioEnFile)
    {
        try
        {
            var ok = await _vocabService.UpdateAsync(id, dto, audioViFile, audioEnFile);
            return ok ? Ok(new { message = "Cập nhật từ vựng tùy chỉnh thành công." }) : NotFound();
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

    [HttpDelete("story-vocabulary-custom/{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var ok = await _vocabService.DeleteAsync(id);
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
