using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Services;
using System;
using System.Threading.Tasks;

namespace sketch_tale.API.Controllers;

[ApiController]
[Route("api/admin/dashboard")]
public class AdminDashboardController : ControllerBase
{
    private readonly IAdminDashboardService _adminDashboardService;

    public AdminDashboardController(IAdminDashboardService adminDashboardService)
    {
        _adminDashboardService = adminDashboardService;
    }

    /// <summary>
    /// 1. GET /overview — Tổng quan: Trả tổng doanh thu, số phụ huynh, số trẻ, số phụ huynh dùng gói trả phí, số truyện, lượt đọc và credit đã sử dụng; kèm số liệu kỳ trước để so sánh.
    /// </summary>
    [HttpGet("overview")]
    [Authorize(Roles = "Admin,admin")]
    public async Task<ActionResult<DashboardOverviewDto>> GetOverview(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var result = await _adminDashboardService.GetOverviewAsync(new DashboardFilterDto
        {
            FromDate = fromDate,
            ToDate = toDate
        });
        return Ok(result);
    }

    /// <summary>
    /// 2. GET /revenue — Doanh thu: Trả doanh thu từ thanh toán thành công theo ngày/tháng, doanh thu từng gói, số giao dịch và số phụ huynh đã thanh toán.
    /// </summary>
    [HttpGet("revenue")]
    [Authorize(Roles = "Admin,admin")]
    public async Task<ActionResult<DashboardRevenueDto>> GetRevenue(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string groupBy = "day")
    {
        var result = await _adminDashboardService.GetRevenueAsync(new DashboardFilterDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            GroupBy = groupBy
        });
        return Ok(result);
    }

    /// <summary>
    /// 3. GET /subscriptions — Gói dịch vụ: Trả số phụ huynh đang sử dụng từng gói, số lượt mua mới và mua tiếp trong khoảng thời gian chọn.
    /// </summary>
    [HttpGet("subscriptions")]
    [Authorize(Roles = "Admin,admin")]
    public async Task<ActionResult<DashboardSubscriptionsDto>> GetSubscriptions(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var result = await _adminDashboardService.GetSubscriptionsAsync(new DashboardFilterDto
        {
            FromDate = fromDate,
            ToDate = toDate
        });
        return Ok(result);
    }

    /// <summary>
    /// 4. GET /users — Người dùng: Trả số người dùng theo vai trò, số phụ huynh và trẻ mới, số người dùng hoạt động theo ngày/tháng.
    /// </summary>
    [HttpGet("users")]
    [Authorize(Roles = "Admin,admin")]
    public async Task<ActionResult<DashboardUsersDto>> GetUsers(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string groupBy = "day")
    {
        var result = await _adminDashboardService.GetUsersAsync(new DashboardFilterDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            GroupBy = groupBy
        });
        return Ok(result);
    }

    /// <summary>
    /// 5. GET /stories — Truyện: Trả số truyện mẫu, truyện đã xuất bản, truyện cá nhân hóa; phân bố theo chủ đề và danh sách truyện được đọc nhiều nhất.
    /// </summary>
    [HttpGet("stories")]
    [Authorize(Roles = "Admin,admin,ContentManager,content manager")]
    public async Task<ActionResult<DashboardStoriesDto>> GetStories([FromQuery] int topLimit = 10)
    {
        var result = await _adminDashboardService.GetStoriesAsync(topLimit);
        return Ok(result);
    }

    /// <summary>
    /// 6. GET /reading — Hoạt động đọc: Trả tổng lượt đọc, số trẻ tham gia đọc, thời gian đọc, tỷ lệ đọc hoàn tất và tỷ lệ trả lời đúng quiz; kèm thống kê theo thời gian.
    /// </summary>
    [HttpGet("reading")]
    [Authorize(Roles = "Admin,admin,ContentManager,content manager")]
    public async Task<ActionResult<DashboardReadingDto>> GetReading(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string groupBy = "day")
    {
        var result = await _adminDashboardService.GetReadingAsync(new DashboardFilterDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            GroupBy = groupBy
        });
        return Ok(result);
    }

    /// <summary>
    /// 7. GET /ai-credits — AI và credit: Trả số lượt tạo nhân vật AI thành công, chi phí AI, lượng credit đã cấp và sử dụng; phân chia theo tính năng và thời gian.
    /// </summary>
    [HttpGet("ai-credits")]
    [Authorize(Roles = "Admin,admin")]
    public async Task<ActionResult<DashboardAiCreditsDto>> GetAiCredits(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string groupBy = "day")
    {
        var result = await _adminDashboardService.GetAiCreditsAsync(new DashboardFilterDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            GroupBy = groupBy
        });
        return Ok(result);
    }

    /// <summary>
    /// 8. GET /moderation — Kiểm duyệt: Trả số báo cáo nội dung theo trạng thái, số báo cáo đã xử lý và số từ khóa/chủ đề đang chờ duyệt.
    /// </summary>
    [HttpGet("moderation")]
    [Authorize(Roles = "Admin,admin")]
    public async Task<ActionResult<DashboardModerationDto>> GetModeration()
    {
        var result = await _adminDashboardService.GetModerationAsync();
        return Ok(result);
    }
}