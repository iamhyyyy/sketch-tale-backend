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
public class StoryQuizCustomController : ControllerBase
{
    private readonly IStoryQuizCustomService _quizService;

    public StoryQuizCustomController(IStoryQuizCustomService quizService)
    {
        _quizService = quizService;
    }

    [HttpGet("story-custom/{storyCustomId}/quizzes")]
    public async Task<ActionResult<IEnumerable<StoryQuizCustomDto>>> GetQuizzesByStory(Guid storyCustomId)
    {
        try
        {
            return Ok(await _quizService.GetQuizzesByStoryAsync(storyCustomId));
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

    [HttpGet("story-pages-custom/{pageId}/quizzes")]
    public async Task<ActionResult<IEnumerable<StoryQuizCustomDto>>> GetQuizzesByPage(Guid pageId)
    {
        try
        {
            return Ok(await _quizService.GetQuizzesByPageAsync(pageId));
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

    [HttpGet("story-quiz-custom/{id}")]
    public async Task<ActionResult<StoryQuizCustomDto>> GetById(Guid id)
    {
        try
        {
            var quiz = await _quizService.GetByIdAsync(id);
            return quiz == null ? NotFound() : Ok(quiz);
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

    [HttpPost("story-pages-custom/{pageId}/quiz")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<StoryQuizCustomDto>> Create(
        Guid pageId,
        [FromForm] CreateStoryQuizCustomDto dto,
        IFormFile? audioFile,
        IFormFile? picFile)
    {
        try
        {
            var quiz = await _quizService.CreateAsync(pageId, dto, audioFile, picFile);
            return CreatedAtAction(nameof(GetById), new { id = quiz.Id }, quiz);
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

    [HttpPut("story-quiz-custom/{id}")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromForm] UpdateStoryQuizCustomDto dto,
        IFormFile? audioFile,
        IFormFile? picFile)
    {
        try
        {
            var ok = await _quizService.UpdateAsync(id, dto, audioFile, picFile);
            return ok ? Ok(new { message = "Cập nhật câu hỏi trắc nghiệm tùy chỉnh thành công." }) : NotFound();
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

    [HttpDelete("story-quiz-custom/{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var ok = await _quizService.DeleteAsync(id);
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
