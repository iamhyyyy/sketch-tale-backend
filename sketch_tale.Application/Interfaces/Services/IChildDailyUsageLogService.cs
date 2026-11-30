using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface IChildDailyUsageLogService
{
    /// <summary>
    /// Ghi nhận hoặc cộng dồn thời gian sử dụng ứng dụng, số nhân vật đã tạo và số truyện đã đọc trong ngày của bé.
    /// Đồng thời tự động cập nhật RemainingTimeLimit của bé.
    /// </summary>
    Task<ChildDailyUsageLogDto> RecordDailyUsageAsync(RecordDailyUsageDto dto);

    /// <summary>
    /// Lấy nhật ký sử dụng hôm nay của bé (kèm thông tin hạn mức còn lại).
    /// </summary>
    Task<ChildDailyUsageLogDto> GetTodayUsageByChildIdAsync(Guid childProfileId);

    /// <summary>
    /// Lấy nhật ký sử dụng của bé theo một ngày cụ thể (LogDate).
    /// </summary>
    Task<ChildDailyUsageLogDto> GetUsageByChildAndDateAsync(Guid childProfileId, DateOnly logDate);

    /// <summary>
    /// Lấy thống kê tổng quan và danh sách lịch sử sử dụng theo ngày của bé (có thể lọc từ ngày - đến ngày).
    /// </summary>
    Task<ChildDailyUsageSummaryDto> GetUsageSummaryByChildIdAsync(
        Guid childProfileId,
        DateOnly? fromDate = null,
        DateOnly? toDate = null);

    /// <summary>
    /// Đặt lại (reset) hạn mức trong ngày (RemainingTimeLimit và RemainingCharacterLimit) cho bé (dành cho Phụ huynh hoặc qua ngày mới).
    /// </summary>
    Task<ChildDailyUsageLogDto> ResetDailyLimitsAsync(Guid childProfileId);
}
