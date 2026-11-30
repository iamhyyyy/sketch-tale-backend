using System;
using System.Collections.Generic;

namespace sketch_tale.Application.DTOs;

/// <summary>
/// DTO dùng để ghi nhận hoặc cộng dồn hoạt động sử dụng trong ngày của bé.
/// </summary>
public class RecordDailyUsageDto
{
    public Guid? ChildProfileId { get; set; }
    public DateOnly? LogDate { get; set; }
    public int AddedDurationSeconds { get; set; } = 0;
    public int AddedCharacterCreatedCount { get; set; } = 0;
    public int AddedStoryReadCount { get; set; } = 0;
}

/// <summary>
/// DTO chi tiết nhật ký sử dụng 1 ngày của bé.
/// </summary>
public class ChildDailyUsageLogDto : BaseFieldDto
{
    public Guid ChildProfileId { get; set; }
    public string ChildNickName { get; set; } = string.Empty;

    public DateOnly LogDate { get; set; }
    public int DurationSecond { get; set; }
    public double DurationMinutes { get; set; }
    public int CharacterCreatedCount { get; set; }
    public int StoryReadCount { get; set; }

    // Thông tin hạn mức trong ngày của bé
    public int DailyTimeLimitMinutes { get; set; }
    public int RemainingTimeLimitMinutes { get; set; }
    public int DailyCharacterLimit { get; set; }
    public int RemainingCharacterLimit { get; set; }
    public bool IsTimeLimitReached { get; set; }
    public bool IsCharacterLimitReached { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// DTO tổng quan thống kê lịch sử sử dụng của bé theo khoảng thời gian (Dashboard phụ huynh & Góc của bé).
/// </summary>
public class ChildDailyUsageSummaryDto
{
    public Guid ChildProfileId { get; set; }
    public string ChildNickName { get; set; } = string.Empty;

    public int TotalActiveDays { get; set; }
    public int TotalDurationSeconds { get; set; }
    public double TotalDurationMinutes { get; set; }
    public double AverageDailyDurationMinutes { get; set; }
    public int TotalCharactersCreated { get; set; }
    public int TotalStoriesRead { get; set; }

    // Hạn mức hiện tại hôm nay của bé
    public int DailyTimeLimitMinutes { get; set; }
    public int RemainingTimeLimitMinutes { get; set; }
    public int DailyCharacterLimit { get; set; }
    public int RemainingCharacterLimit { get; set; }

    public List<ChildDailyUsageLogDto> DailyLogs { get; set; } = new();
}
