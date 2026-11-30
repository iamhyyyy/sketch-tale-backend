using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Services;
using System;
using System.Threading.Tasks;

namespace sketch_tale.API.Controllers;

[ApiController]
[Authorize]
[Route("api/child-daily-usage-logs")]
public class ChildDailyUsageLogController : ControllerBase
{
    private readonly IChildDailyUsageLogService _childDailyUsageLogService;

    public ChildDailyUsageLogController(IChildDailyUsageLogService childDailyUsageLogService)
    {
        _childDailyUsageLogService = childDailyUsageLogService;
    }

    /// <summary>
    /// Ghi nhận hoặc cộng dồn hoạt động sử dụng trong ngày của bé (thời gian dùng app, số nhân vật tạo, số truyện đọc).
    /// Đồng thời tự động tính lại thời gian còn lại trong ngày (RemainingTimeLimit).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "child,Child,parent,Parent")]
    public async Task<ActionResult<ChildDailyUsageLogDto>> RecordDailyUsage([FromBody] RecordDailyUsageDto dto)
    {
        try
        {
            var result = await _childDailyUsageLogService.RecordDailyUsageAsync(dto);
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
    /// Lấy nhật ký sử dụng hôm nay của bé (kèm thời gian & lượt tạo nhân vật còn lại trong ngày).
    /// </summary>
    [HttpGet("child-profiles/{childProfileId}/today")]
    [Authorize(Roles = "parent,Parent,child,Child")]
    public async Task<ActionResult<ChildDailyUsageLogDto>> GetTodayUsageByChild(Guid childProfileId)
    {
        try
        {
            var result = await _childDailyUsageLogService.GetTodayUsageByChildIdAsync(childProfileId);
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
    /// Lấy nhật ký sử dụng của bé theo một ngày cụ thể (định dạng logDate: yyyy-MM-dd).
    /// </summary>
    [HttpGet("child-profiles/{childProfileId}/by-date/{logDate}")]
    [Authorize(Roles = "parent,Parent,child,Child")]
    public async Task<ActionResult<ChildDailyUsageLogDto>> GetUsageByChildAndDate(Guid childProfileId, DateOnly logDate)
    {
        try
        {
            var result = await _childDailyUsageLogService.GetUsageByChildAndDateAsync(childProfileId, logDate);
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
    /// Lấy tổng quan thống kê và lịch sử hoạt động theo ngày của bé (có thể lọc theo khoảng ngày fromDate - toDate định dạng yyyy-MM-dd).
    /// </summary>
    [HttpGet("child-profiles/{childProfileId}")]
    [Authorize(Roles = "parent,Parent,child,Child")]
    public async Task<ActionResult<ChildDailyUsageSummaryDto>> GetUsageSummaryByChild(
        Guid childProfileId,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null)
    {
        try
        {
            var result = await _childDailyUsageLogService.GetUsageSummaryByChildIdAsync(childProfileId, fromDate, toDate);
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
    /// Khôi phục (reset) lại hạn mức thời gian (RemainingTimeLimit) và lượt tạo nhân vật (RemainingCharacterLimit) trong ngày cho bé.
    /// </summary>
    [HttpPut("child-profiles/{childProfileId}/reset-daily-limits")]
    [Authorize(Roles = "parent,Parent")]
    public async Task<ActionResult<ChildDailyUsageLogDto>> ResetDailyLimits(Guid childProfileId)
    {
        try
        {
            var result = await _childDailyUsageLogService.ResetDailyLimitsAsync(childProfileId);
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
