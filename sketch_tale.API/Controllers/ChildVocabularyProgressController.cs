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
[Route("api/child-vocabulary-progresses")]
public class ChildVocabularyProgressController : ControllerBase
{
    private readonly IChildVocabularyProgressService _childVocabularyProgressService;

    public ChildVocabularyProgressController(IChildVocabularyProgressService childVocabularyProgressService)
    {
        _childVocabularyProgressService = childVocabularyProgressService;
    }

    /// <summary>
    /// Ghi nhận bé nhấn nghe phát âm 1 từ vựng (tự tạo mới hoặc cộng dồn số lần nghe TotalListenCount).
    /// </summary>
    [HttpPost("listen")]
    [Authorize(Roles = "child,Child")]
    public async Task<ActionResult<ChildVocabularyProgressDto>> RecordListen([FromBody] RecordVocabularyListenDto dto)
    {
        try
        {
            var result = await _childVocabularyProgressService.RecordListenAsync(dto);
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
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Ghi nhận kết quả bé trả lời câu hỏi / ôn tập cho 1 từ vựng (tự cộng dồn TotalQuizAttempts, CorrectAnswersCount hoặc WrongAnswersCount).
    /// </summary>
    [HttpPost("quiz-attempt")]
    [Authorize(Roles = "child,Child")]
    public async Task<ActionResult<ChildVocabularyProgressDto>> RecordQuizAttempt([FromBody] RecordVocabularyQuizAttemptDto dto)
    {
        try
        {
            var result = await _childVocabularyProgressService.RecordQuizAttemptAsync(dto);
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
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Lấy tổng quan và toàn bộ danh sách từ vựng bé đã học (dùng cho Góc của bé & Dashboard của phụ huynh).
    /// </summary>
    [HttpGet("child-profiles/{childProfileId}")]
    [Authorize(Roles = "parent,Parent,child,Child")]
    public async Task<ActionResult<ChildVocabularySummaryDto>> GetProgressByChild(Guid childProfileId)
    {
        try
        {
            var result = await _childVocabularyProgressService.GetProgressByChildIdAsync(childProfileId);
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

    /// <summary>
    /// Lấy chi tiết tiến độ học của bé đối với 1 từ vựng cụ thể.
    /// </summary>
    [HttpGet("child-profiles/{childProfileId}/vocabularies/{vocabularyTemplateId}")]
    [Authorize(Roles = "parent,Parent,child,Child")]
    public async Task<ActionResult<ChildVocabularyProgressDto>> GetProgressByVocabulary(
        Guid childProfileId,
        Guid vocabularyTemplateId)
    {
        try
        {
            var result = await _childVocabularyProgressService.GetProgressByVocabularyAsync(childProfileId, vocabularyTemplateId);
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

    /// <summary>
    /// Lấy danh sách toàn bộ từ vựng trong một cuốn truyện mẫu kèm tiến độ học tập của bé trên từng từ.
    /// </summary>
    [HttpGet("child-profiles/{childProfileId}/stories/{storyTemplateId}")]
    [Authorize(Roles = "parent,Parent,child,Child")]
    public async Task<ActionResult<IEnumerable<ChildVocabularyProgressDto>>> GetProgressByChildAndStory(
        Guid childProfileId,
        Guid storyTemplateId)
    {
        try
        {
            var result = await _childVocabularyProgressService.GetProgressByChildAndStoryAsync(childProfileId, storyTemplateId);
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

    /// <summary>
    /// Lấy danh sách từ vựng trên một trang truyện cụ thể kèm tiến độ học tập của bé.
    /// </summary>
    [HttpGet("child-profiles/{childProfileId}/story-pages/{storyPageTemplateId}")]
    [Authorize(Roles = "parent,Parent,child,Child")]
    public async Task<ActionResult<IEnumerable<ChildVocabularyProgressDto>>> GetProgressByChildAndPage(
        Guid childProfileId,
        Guid storyPageTemplateId)
    {
        try
        {
            var result = await _childVocabularyProgressService.GetProgressByChildAndPageAsync(childProfileId, storyPageTemplateId);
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

    /// <summary>
    /// Đặt lại (reset) tiến độ của 1 từ vựng về 0 để bé học/ôn tập lại từ đầu.
    /// </summary>
    [HttpPut("{id}/reset")]
    [Authorize(Roles = "parent,Parent,child,Child")]
    public async Task<ActionResult<ChildVocabularyProgressDto>> ResetVocabularyProgress(Guid id)
    {
        try
        {
            var result = await _childVocabularyProgressService.ResetVocabularyProgressAsync(id);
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
}
