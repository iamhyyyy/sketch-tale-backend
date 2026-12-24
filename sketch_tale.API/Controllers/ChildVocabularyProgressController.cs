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
    /// Ghi nhận bé nhấn nghe phát âm 1 từ vựng (tự cộng dồn TotalListenCount và đánh dấu IsLearned = true).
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
    /// Đánh dấu một từ vựng đã học (IsLearned = true) hoặc chưa học (IsLearned = false).
    /// </summary>
    [HttpPost("mark-learned")]
    [Authorize(Roles = "child,Child,parent,Parent")]
    public async Task<ActionResult<ChildVocabularyProgressDto>> MarkLearned([FromBody] MarkVocabularyLearnedDto dto)
    {
        try
        {
            var result = await _childVocabularyProgressService.MarkLearnedAsync(dto);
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
    /// Lấy tổng quan và toàn bộ danh sách tiến độ từ vựng của bé (số từ đã học, chưa học, tổng lượt nghe).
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
    /// Lấy chi tiết trạng thái học của bé đối với 1 từ vựng cụ thể.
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
    /// Lấy danh sách từ vựng trong một cuốn truyện mẫu kèm trạng thái đã học hay chưa của bé
    /// (nếu truyền visitedPageIds sẽ chỉ trả về các trang thuộc nhánh bé đã đi).
    /// </summary>
    [HttpGet("child-profiles/{childProfileId}/stories/{storyTemplateId}")]
    [Authorize(Roles = "parent,Parent,child,Child")]
    public async Task<ActionResult<IEnumerable<ChildVocabularyProgressDto>>> GetProgressByChildAndStory(
        Guid childProfileId,
        Guid storyTemplateId,
        [FromQuery] List<Guid>? visitedPageIds = null)
    {
        try
        {
            var result = await _childVocabularyProgressService.GetProgressByChildAndStoryAsync(
                childProfileId,
                storyTemplateId,
                visitedPageIds);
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
    /// Lấy danh sách từ vựng trên một trang truyện cụ thể kèm trạng thái đã học hay chưa của bé.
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
    /// Tổng hợp danh sách từ vựng theo các trang truyện mà bé đã chọn/đi qua trong nhánh đọc.
    /// </summary>
    [HttpPost("child-profiles/{childProfileId}/by-visited-pages")]
    [Authorize(Roles = "parent,Parent,child,Child")]
    public async Task<ActionResult<IEnumerable<ChildVocabularyProgressDto>>> GetProgressByChildAndVisitedPages(
        Guid childProfileId,
        [FromBody] GenerateReadingVocabRequestDto dto)
    {
        try
        {
            var result = await _childVocabularyProgressService.GetProgressByChildAndVisitedPagesAsync(childProfileId, dto);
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
    /// Đặt lại (reset) tiến độ của 1 từ vựng về chưa học (IsLearned = false, TotalListenCount = 0).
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
