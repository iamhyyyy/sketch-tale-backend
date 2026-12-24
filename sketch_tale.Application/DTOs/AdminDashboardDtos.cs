using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;

namespace sketch_tale.Application.DTOs;

// =========================================================================
// 0. COMMON FILTER & COMPARISON DTOs
// =========================================================================
public class DashboardFilterDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    /// <summary>
    /// "day" (mặc định) hoặc "month" để gom nhóm chuỗi thời gian.
    /// </summary>
    public string GroupBy { get; set; } = "day";
}

public class MetricComparisonDto<T>
{
    public T CurrentPeriod { get; set; } = default!;
    public T PreviousPeriod { get; set; } = default!;
    public T TotalAllTime { get; set; } = default!;
    public double GrowthPercentage { get; set; }
}

// =========================================================================
// 1. GET /overview — Tổng quan
// =========================================================================
public class DashboardOverviewDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public DateTime PreviousFromDate { get; set; }
    public DateTime PreviousToDate { get; set; }

    public MetricComparisonDto<decimal> Revenue { get; set; } = new();
    public MetricComparisonDto<int> ParentsCount { get; set; } = new();
    public MetricComparisonDto<int> ChildrenCount { get; set; } = new();
    public MetricComparisonDto<int> PaidParentsCount { get; set; } = new();
    public MetricComparisonDto<int> StoriesCount { get; set; } = new();
    public MetricComparisonDto<int> ReadingSessionsCount { get; set; } = new();
    public MetricComparisonDto<int> CreditsUsed { get; set; } = new();
}

// =========================================================================
// 2. GET /revenue — Doanh thu
// =========================================================================
public class DashboardRevenueDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string GroupBy { get; set; } = "day";

    public decimal TotalRevenue { get; set; }
    public int TotalSuccessfulTransactions { get; set; }
    public int TotalPayingParents { get; set; }

    public List<RevenueByPeriodItemDto> RevenueByTime { get; set; } = new();
    public List<RevenueByPlanItemDto> RevenueByPlan { get; set; } = new();
}

public class RevenueByPeriodItemDto
{
    public string Period { get; set; } = string.Empty; // "2026-11-30" hoặc "2026-11"
    public decimal Revenue { get; set; }
    public int TransactionsCount { get; set; }
    public int PayingParentsCount { get; set; }
}

public class RevenueByPlanItemDto
{
    public Guid SubscriptionPlanId { get; set; }
    public string PlanCode { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public decimal PlanPrice { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TransactionsCount { get; set; }
    public int PayingParentsCount { get; set; }
}

// =========================================================================
// 3. GET /subscriptions — Gói dịch vụ
// =========================================================================
public class DashboardSubscriptionsDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }

    public int TotalParents { get; set; }
    public int TotalActivePaidSubscriptions { get; set; }
    public int NewPurchasesInPeriod { get; set; }
    public int RenewalsInPeriod { get; set; }

    public List<PlanSubscriptionStatDto> PlanBreakdown { get; set; } = new();
}

public class PlanSubscriptionStatDto
{
    public Guid SubscriptionPlanId { get; set; }
    public string PlanCode { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int CurrentActiveParentsCount { get; set; }
    public int NewPurchasesCount { get; set; }
    public int RenewalsCount { get; set; }
}

// =========================================================================
// 4. GET /users — Người dùng
// =========================================================================
public class DashboardUsersDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string GroupBy { get; set; } = "day";

    public int TotalUsers { get; set; }
    public int TotalParents { get; set; }
    public int TotalChildren { get; set; }
    public int NewParentsInPeriod { get; set; }
    public int NewChildrenInPeriod { get; set; }
    public int ActiveUsersInPeriod { get; set; }

    public List<RoleUserCountDto> UsersByRole { get; set; } = new();
    public List<UserActivityByPeriodDto> ActivityByTime { get; set; } = new();
}

public class RoleUserCountDto
{
    public string RoleName { get; set; } = string.Empty;
    public int UserCount { get; set; }
}

public class UserActivityByPeriodDto
{
    public string Period { get; set; } = string.Empty;
    public int NewParentsCount { get; set; }
    public int NewChildrenCount { get; set; }
    public int ActiveChildrenCount { get; set; }
    public int ActiveUsersCount { get; set; }
}

// =========================================================================
// 5. GET /stories — Truyện
// =========================================================================
public class DashboardStoriesDto
{
    public int TotalStoryTemplates { get; set; }
    public int PublishedStoryTemplates { get; set; }
    public int DraftOrPendingStoryTemplates { get; set; }
    public int InactiveStoryTemplates { get; set; }

    public int TotalPersonalizedStories { get; set; }
    public int CompletedPersonalizedStories { get; set; }
    public int InProgressPersonalizedStories { get; set; }

    public List<StoryByThemeItemDto> StoriesByTheme { get; set; } = new();
    public List<TopReadStoryItemDto> MostReadStories { get; set; } = new();
}

public class StoryByThemeItemDto
{
    public Guid EducationThemeId { get; set; }
    public string ThemeNameVi { get; set; } = string.Empty;
    public string ThemeNameEn { get; set; } = string.Empty;
    public int TotalTemplatesCount { get; set; }
    public int PublishedTemplatesCount { get; set; }
    public int PersonalizedStoriesCount { get; set; }
}

public class TopReadStoryItemDto
{
    public Guid StoryTemplateId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CoverImageUrl { get; set; } = string.Empty;
    public string ThemeNameVi { get; set; } = string.Empty;
    public int TotalReadingSessions { get; set; }
    public int CompletedReadingSessions { get; set; }
    public int UniqueChildrenReaders { get; set; }
    public int TotalReadDurationSeconds { get; set; }
}

// =========================================================================
// 6. GET /reading — Hoạt động đọc
// =========================================================================
public class DashboardReadingDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string GroupBy { get; set; } = "day";

    public int TotalReadingSessions { get; set; }
    public int CompletedReadingSessions { get; set; }
    public int ParticipatingChildrenCount { get; set; }
    public int TotalReadDurationSeconds { get; set; }
    public double TotalReadDurationMinutes { get; set; }
    public double CompletionRatePercentage { get; set; }

    public int TotalQuizAnswers { get; set; }
    public int CorrectQuizAnswers { get; set; }
    public double QuizAccuracyPercentage { get; set; }

    public List<ReadingByPeriodItemDto> ReadingByTime { get; set; } = new();
}

public class ReadingByPeriodItemDto
{
    public string Period { get; set; } = string.Empty;
    public int TotalSessions { get; set; }
    public int CompletedSessions { get; set; }
    public int ParticipatingChildrenCount { get; set; }
    public int ReadDurationSeconds { get; set; }
    public double CompletionRatePercentage { get; set; }
    public int TotalQuizAnswers { get; set; }
    public int CorrectQuizAnswers { get; set; }
    public double QuizAccuracyPercentage { get; set; }
}

// =========================================================================
// 7. GET /ai-credits — AI và credit
// =========================================================================
public class DashboardAiCreditsDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string GroupBy { get; set; } = "day";

    public int TotalAiGenerations { get; set; }
    public int SuccessfulAiCharacterGenerations { get; set; }
    public int FailedAiCharacterGenerations { get; set; }
    public double TotalAiCostAmount { get; set; }
    public int TotalAiTokensUsed { get; set; }

    public int TotalCreditsGranted { get; set; }
    public int TotalCreditsUsed { get; set; }
    public int TotalCreditsRefunded { get; set; }

    public List<CreditByFeatureItemDto> CreditsByFeature { get; set; } = new();
    public List<AiCreditByPeriodItemDto> AiCreditsByTime { get; set; } = new();
}

public class CreditByFeatureItemDto
{
    public string FeatureKey { get; set; } = string.Empty;
    public string FeatureNameVi { get; set; } = string.Empty;
    public int TotalCreditsUsed { get; set; }
    public int TransactionsCount { get; set; }
}

public class AiCreditByPeriodItemDto
{
    public string Period { get; set; } = string.Empty;
    public int SuccessfulAiGenerations { get; set; }
    public double AiCostAmount { get; set; }
    public int CreditsGranted { get; set; }
    public int CreditsUsed { get; set; }
}

// =========================================================================
// 8. GET /moderation — Kiểm duyệt
// =========================================================================
public class DashboardModerationDto
{
    public int TotalContentReports { get; set; }
    public int PendingReportsCount { get; set; }
    public int ProcessingReportsCount { get; set; }
    public int ResolvedReportsCount { get; set; }
    public int DismissedReportsCount { get; set; }
    public int TotalHandledReportsCount { get; set; } // Resolve + Dismissed

    public int TotalRestrictedKeywords { get; set; }
    public int PendingRestrictedKeywordsCount { get; set; } // Draft + Pending
    public int ActiveRestrictedKeywordsCount { get; set; }

    public int TotalProhibitedThemes { get; set; }
    public int PendingProhibitedThemesCount { get; set; } // Draft + Pending
    public int ActiveProhibitedThemesCount { get; set; }

    public int TotalPendingCharactersApprovalCount { get; set; }

    public List<ReportStatusBreakdownDto> ReportsByStatus { get; set; } = new();
    public List<ReportTargetBreakdownDto> ReportsByTargetType { get; set; } = new();
}

public class ReportStatusBreakdownDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class ReportTargetBreakdownDto
{
    public string TargetType { get; set; } = string.Empty;
    public int Count { get; set; }
}

// =========================================================================
// Query projection models returned by IAdminDashboardRepository
// (kept in AdminDashboardDtos.cs to preserve AsNoTracking projections)
// =========================================================================

public record DashboardPaymentRecord(
    decimal Amount,
    DateTime EffectiveDate,
    Guid ParentProfileId,
    Guid SubscriptionPlanId = default);

public record DashboardParentRecord(
    Guid Id,
    DateTime CreatedAt,
    Guid SubscriptionPlanId);

public record DashboardChildRecord(
    Guid Id,
    DateTime CreatedAt);

public record DashboardSubscriptionRecord(
    Guid Id,
    Guid ParentProfileId,
    Guid SubscriptionPlanId,
    DateTime StartDate,
    SubscriptionStatus Status);

public record DashboardPlanRecord(
    Guid Id,
    string Code,
    string Name,
    decimal Price);

public record DashboardUserRecord(
    Guid Id,
    DateTime CreatedAt,
    DateTime? LastLoginAt);

public record DashboardRoleRecord(
    Guid Id,
    string Name);

public record DashboardUserRoleRecord(
    Guid UserId,
    Guid RoleId);

public record DashboardDailyUsageRecord(
    Guid ChildProfileId,
    DateOnly LogDate);

public record DashboardReadingLogRecord(
    Guid Id,
    Guid ChildProfileId,
    Guid GeneratedStoryId,
    bool IsCompleted,
    int ReadDurationSeconds,
    DateTime CreatedAt);

public record DashboardThemeRecord(
    Guid Id,
    string NameVi,
    string NameEn);

public record DashboardStoryTemplateRecord(
    Guid Id,
    Guid EducationThemeId,
    string Title,
    string CoverImageUrl,
    CommonStatus Status);

public record DashboardGeneratedStoryRecord(
    Guid Id,
    Guid ChildProfileId,
    Guid StoryId,
    GeneratedStoryStatus Status);

public record DashboardQuizAnswerRecord(
    Guid Id,
    Guid ReadingLogId,
    bool IsCorrect,
    DateTime CreatedAt);

public record DashboardAiGenerationRecord(
    Guid Id,
    AIGenStatus AIGenStatus,
    DateTime CreatedAt);

public record DashboardAiUsageRecord(
    AIActionType ActionType,
    int TokenUsed,
    float CostAmount,
    DateTime CreatedAt);

public record DashboardCreditLogRecord(
    ActionType ActionType,
    string? FeatureKey,
    int Amount,
    DateTime CreatedAt);

public record DashboardCreditCostRecord(
    string FeatureKey,
    string FeatureNameVi);

public record DashboardContentReportRecord(
    ContentReportStatus Status,
    ReportTargetType TargetType);

// =========================================================================
// Bundled data containers per dashboard endpoint
// =========================================================================

public class DashboardOverviewData
{
    public List<DashboardPaymentRecord> SuccessPayments { get; set; } = new();
    public List<DashboardParentRecord> Parents { get; set; } = new();
    public List<DashboardChildRecord> Children { get; set; } = new();
    public List<DashboardSubscriptionRecord> PaidSubscriptions { get; set; } = new();
    public List<DateTime> StoryTemplateCreatedDates { get; set; } = new();
    public List<DateTime> GeneratedStoryCreatedDates { get; set; } = new();
    public List<DateTime> ReadingLogCreatedDates { get; set; } = new();
    public List<DashboardCreditLogRecord> SpentCredits { get; set; } = new();
}

public class DashboardRevenueData
{
    public List<DashboardPlanRecord> Plans { get; set; } = new();
    public List<DashboardPaymentRecord> SuccessPayments { get; set; } = new();
}

public class DashboardSubscriptionsData
{
    public List<DashboardPlanRecord> Plans { get; set; } = new();
    public List<DashboardParentRecord> Parents { get; set; } = new();
    public List<DashboardSubscriptionRecord> ActiveOrExpiredSubscriptions { get; set; } = new();
}

public class DashboardUsersData
{
    public List<DashboardUserRecord> Users { get; set; } = new();
    public List<DashboardRoleRecord> Roles { get; set; } = new();
    public List<DashboardUserRoleRecord> UserRoles { get; set; } = new();
    public List<DashboardParentRecord> Parents { get; set; } = new();
    public List<DashboardChildRecord> Children { get; set; } = new();
    public List<DashboardDailyUsageRecord> DailyUsageLogs { get; set; } = new();
    public List<DashboardReadingLogRecord> ReadingLogs { get; set; } = new();
}

public class DashboardStoriesData
{
    public List<DashboardThemeRecord> Themes { get; set; } = new();
    public List<DashboardStoryTemplateRecord> StoryTemplates { get; set; } = new();
    public List<DashboardGeneratedStoryRecord> GeneratedStories { get; set; } = new();
    public List<DashboardReadingLogRecord> ReadingLogs { get; set; } = new();
}

public class DashboardReadingData
{
    public List<DashboardReadingLogRecord> ReadingLogs { get; set; } = new();
    public List<DashboardQuizAnswerRecord> QuizAnswers { get; set; } = new();
}

public class DashboardAiCreditsData
{
    public List<DashboardAiGenerationRecord> AiGenerations { get; set; } = new();
    public List<DashboardAiUsageRecord> AiUsageLogs { get; set; } = new();
    public List<DashboardCreditLogRecord> CreditLogs { get; set; } = new();
    public List<DashboardCreditCostRecord> CreditCosts { get; set; } = new();
}

public class DashboardModerationData
{
    public List<DashboardContentReportRecord> ContentReports { get; set; } = new();
    public List<CommonStatus> RestrictedKeywordStatuses { get; set; } = new();
    public List<CommonStatus> ProhibitedThemeStatuses { get; set; } = new();
    public int PendingCharactersApprovalCount { get; set; }
}
