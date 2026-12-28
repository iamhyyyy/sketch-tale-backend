using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services;

public class AdminDashboardService : IAdminDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private static readonly Guid FreePlanId = Guid.Parse("66666666-6666-6666-6666-666666666666");

    public AdminDashboardService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // =========================================================================
    // 1. GET /overview — Tổng quan
    // =========================================================================
    public async Task<DashboardOverviewDto> GetOverviewAsync(DashboardFilterDto filter)
    {
        var (from, to, prevFrom, prevTo, _) = ResolveDateRange(filter);

        var data = await _unitOfWork.AdminDashboardRepository.GetOverviewDataAsync(FreePlanId);

        // 1. Doanh thu (PaymentTransactions với Status == Success)
        decimal totalRevenueAllTime = data.SuccessPayments.Sum(p => p.Amount);
        decimal currentRevenue = data.SuccessPayments.Where(p => p.EffectiveDate >= from && p.EffectiveDate <= to).Sum(p => p.Amount);
        decimal prevRevenue = data.SuccessPayments.Where(p => p.EffectiveDate >= prevFrom && p.EffectiveDate < prevTo).Sum(p => p.Amount);

        // 2. Số phụ huynh
        int totalParentsAllTime = data.Parents.Count;
        int currentParents = data.Parents.Count(p => p.CreatedAt >= from && p.CreatedAt <= to);
        int prevParents = data.Parents.Count(p => p.CreatedAt >= prevFrom && p.CreatedAt < prevTo);

        // 3. Số trẻ
        int totalChildrenAllTime = data.Children.Count;
        int currentChildren = data.Children.Count(c => c.CreatedAt >= from && c.CreatedAt <= to);
        int prevChildren = data.Children.Count(c => c.CreatedAt >= prevFrom && c.CreatedAt < prevTo);

        // 4. Số phụ huynh dùng gói trả phí
        var paidParentIdsFromProfile = data.Parents
            .Where(p => p.SubscriptionPlanId != FreePlanId)
            .Select(p => p.Id)
            .ToHashSet();

        foreach (var sub in data.PaidSubscriptions.Where(s => s.Status == SubscriptionStatus.Active))
        {
            paidParentIdsFromProfile.Add(sub.ParentProfileId);
        }

        int totalPaidParentsAllTime = paidParentIdsFromProfile.Count;
        int currentPaidParents = data.PaidSubscriptions
            .Where(s => s.StartDate >= from && s.StartDate <= to)
            .Select(s => s.ParentProfileId)
            .Union(data.SuccessPayments.Where(p => p.EffectiveDate >= from && p.EffectiveDate <= to && p.Amount > 0).Select(p => p.ParentProfileId))
            .Distinct()
            .Count();

        int prevPaidParents = data.PaidSubscriptions
            .Where(s => s.StartDate >= prevFrom && s.StartDate < prevTo)
            .Select(s => s.ParentProfileId)
            .Union(data.SuccessPayments.Where(p => p.EffectiveDate >= prevFrom && p.EffectiveDate < prevTo && p.Amount > 0).Select(p => p.ParentProfileId))
            .Distinct()
            .Count();

        // 5. Số truyện (StoryTemplates + GeneratedStories)
        int totalStoriesAllTime = data.StoryTemplateCreatedDates.Count + data.GeneratedStoryCreatedDates.Count;
        int currentStories = data.StoryTemplateCreatedDates.Count(d => d >= from && d <= to) + data.GeneratedStoryCreatedDates.Count(d => d >= from && d <= to);
        int prevStories = data.StoryTemplateCreatedDates.Count(d => d >= prevFrom && d < prevTo) + data.GeneratedStoryCreatedDates.Count(d => d >= prevFrom && d < prevTo);

        // 6. Lượt đọc (ReadingLogs)
        int totalReadingsAllTime = data.ReadingLogCreatedDates.Count;
        int currentReadings = data.ReadingLogCreatedDates.Count(d => d >= from && d <= to);
        int prevReadings = data.ReadingLogCreatedDates.Count(d => d >= prevFrom && d < prevTo);

        // 7. Credit đã sử dụng (CreditTransactionLogs với ActionType == Spend)
        int totalCreditsUsedAllTime = data.SpentCredits.Sum(c => c.Amount);
        int currentCreditsUsed = data.SpentCredits.Where(c => c.CreatedAt >= from && c.CreatedAt <= to).Sum(c => c.Amount);
        int prevCreditsUsed = data.SpentCredits.Where(c => c.CreatedAt >= prevFrom && c.CreatedAt < prevTo).Sum(c => c.Amount);

        return new DashboardOverviewDto
        {
            FromDate = from,
            ToDate = to,
            PreviousFromDate = prevFrom,
            PreviousToDate = prevTo,
            Revenue = BuildComparison(currentRevenue, prevRevenue, totalRevenueAllTime),
            ParentsCount = BuildComparison(currentParents, prevParents, totalParentsAllTime),
            ChildrenCount = BuildComparison(currentChildren, prevChildren, totalChildrenAllTime),
            PaidParentsCount = BuildComparison(currentPaidParents, prevPaidParents, totalPaidParentsAllTime),
            StoriesCount = BuildComparison(currentStories, prevStories, totalStoriesAllTime),
            ReadingSessionsCount = BuildComparison(currentReadings, prevReadings, totalReadingsAllTime),
            CreditsUsed = BuildComparison(currentCreditsUsed, prevCreditsUsed, totalCreditsUsedAllTime)
        };
    }

    // =========================================================================
    // 2. GET /revenue — Doanh thu
    // =========================================================================
    public async Task<DashboardRevenueDto> GetRevenueAsync(DashboardFilterDto filter)
    {
        var (from, to, _, _, groupBy) = ResolveDateRange(filter);

        var data = await _unitOfWork.AdminDashboardRepository.GetRevenueDataAsync();

        var filteredPayments = data.SuccessPayments
            .Where(x => x.EffectiveDate >= from && x.EffectiveDate <= to)
            .ToList();

        var revenueByTime = filteredPayments
            .GroupBy(x => FormatPeriodKey(x.EffectiveDate, groupBy))
            .OrderBy(g => g.Key)
            .Select(g => new RevenueByPeriodItemDto
            {
                Period = g.Key,
                Revenue = g.Sum(x => x.Amount),
                TransactionsCount = g.Count(),
                PayingParentsCount = g.Select(x => x.ParentProfileId).Distinct().Count()
            })
            .ToList();

        var revenueByPlan = data.Plans.Select(plan =>
        {
            var planTxs = filteredPayments.Where(x => x.SubscriptionPlanId == plan.Id).ToList();
            return new RevenueByPlanItemDto
            {
                SubscriptionPlanId = plan.Id,
                PlanCode = plan.Code,
                PlanName = plan.Name,
                PlanPrice = plan.Price,
                TotalRevenue = planTxs.Sum(x => x.Amount),
                TransactionsCount = planTxs.Count,
                PayingParentsCount = planTxs.Select(x => x.ParentProfileId).Distinct().Count()
            };
        }).ToList();

        return new DashboardRevenueDto
        {
            FromDate = from,
            ToDate = to,
            GroupBy = groupBy,
            TotalRevenue = filteredPayments.Sum(x => x.Amount),
            TotalSuccessfulTransactions = filteredPayments.Count,
            TotalPayingParents = filteredPayments.Select(x => x.ParentProfileId).Distinct().Count(),
            RevenueByTime = revenueByTime,
            RevenueByPlan = revenueByPlan
        };
    }

    // =========================================================================
    // 3. GET /subscriptions — Gói dịch vụ
    // =========================================================================
    public async Task<DashboardSubscriptionsDto> GetSubscriptionsAsync(DashboardFilterDto filter)
    {
        var (from, to, _, _, _) = ResolveDateRange(filter);

        var data = await _unitOfWork.AdminDashboardRepository.GetSubscriptionsDataAsync();

        // Xác định lượt mua đầu tiên của từng phụ huynh cho các gói trả phí để phân biệt Mua mới vs Mua tiếp (Gia hạn)
        var firstPaidSubIdByParent = data.ActiveOrExpiredSubscriptions
            .Where(s => s.SubscriptionPlanId != FreePlanId)
            .GroupBy(s => s.ParentProfileId)
            .ToDictionary(g => g.Key, g => g.OrderBy(s => s.StartDate).First().Id);

        var subsInPeriod = data.ActiveOrExpiredSubscriptions
            .Where(s => s.StartDate >= from && s.StartDate <= to)
            .ToList();

        var planBreakdown = new List<PlanSubscriptionStatDto>();
        int totalNewPurchases = 0;
        int totalRenewals = 0;

        foreach (var plan in data.Plans)
        {
            int activeParentsOnPlan = data.Parents.Count(p => p.SubscriptionPlanId == plan.Id);
            var planSubsInPeriod = subsInPeriod.Where(s => s.SubscriptionPlanId == plan.Id).ToList();

            int newPurchases = 0;
            int renewals = 0;

            foreach (var sub in planSubsInPeriod)
            {
                if (plan.Id == FreePlanId)
                {
                    newPurchases++;
                }
                else if (firstPaidSubIdByParent.TryGetValue(sub.ParentProfileId, out var firstSubId) && firstSubId == sub.Id)
                {
                    newPurchases++;
                }
                else
                {
                    renewals++;
                }
            }

            if (plan.Id != FreePlanId)
            {
                totalNewPurchases += newPurchases;
                totalRenewals += renewals;
            }

            planBreakdown.Add(new PlanSubscriptionStatDto
            {
                SubscriptionPlanId = plan.Id,
                PlanCode = plan.Code,
                PlanName = plan.Name,
                Price = plan.Price,
                CurrentActiveParentsCount = activeParentsOnPlan,
                NewPurchasesCount = newPurchases,
                RenewalsCount = renewals
            });
        }

        int activePaidParents = data.Parents.Count(p => p.SubscriptionPlanId != FreePlanId);

        return new DashboardSubscriptionsDto
        {
            FromDate = from,
            ToDate = to,
            TotalParents = data.Parents.Count,
            TotalActivePaidSubscriptions = activePaidParents,
            NewPurchasesInPeriod = totalNewPurchases,
            RenewalsInPeriod = totalRenewals,
            PlanBreakdown = planBreakdown
        };
    }

    // =========================================================================
    // 4. GET /users — Người dùng
    // =========================================================================
    public async Task<DashboardUsersDto> GetUsersAsync(DashboardFilterDto filter)
    {
        var (from, to, _, _, groupBy) = ResolveDateRange(filter);

        var data = await _unitOfWork.AdminDashboardRepository.GetUsersDataAsync(from, to);

        var roleCounts = data.Roles.Select(r => new RoleUserCountDto
        {
            RoleName = r.Name,
            UserCount = data.UserRoles.Count(ur => ur.RoleId == r.Id)
        }).ToList();

        var dailyUsageLogs = data.DailyUsageLogs
            .Select(d => new { d.ChildProfileId, DateTime = d.LogDate.ToDateTime(TimeOnly.MinValue) })
            .ToList();

        int newParentsInPeriod = data.Parents.Count(p => p.CreatedAt >= from && p.CreatedAt <= to);
        int newChildrenInPeriod = data.Children.Count(c => c.CreatedAt >= from && c.CreatedAt <= to);

        var activeUserIdsInPeriod = data.Users
            .Where(u => (u.LastLoginAt.HasValue && u.LastLoginAt.Value >= from && u.LastLoginAt.Value <= to)
                        || (u.CreatedAt >= from && u.CreatedAt <= to))
            .Select(u => u.Id)
            .Union(dailyUsageLogs.Select(d => d.ChildProfileId))
            .Union(data.ReadingLogs.Select(r => r.ChildProfileId))
            .Distinct()
            .ToList();

        var allPeriodKeys = new HashSet<string>();
        foreach (var p in data.Parents.Where(p => p.CreatedAt >= from && p.CreatedAt <= to))
            allPeriodKeys.Add(FormatPeriodKey(p.CreatedAt, groupBy));
        foreach (var c in data.Children.Where(c => c.CreatedAt >= from && c.CreatedAt <= to))
            allPeriodKeys.Add(FormatPeriodKey(c.CreatedAt, groupBy));
        foreach (var u in data.Users.Where(u => u.LastLoginAt.HasValue && u.LastLoginAt.Value >= from && u.LastLoginAt.Value <= to))
            allPeriodKeys.Add(FormatPeriodKey(u.LastLoginAt!.Value, groupBy));
        foreach (var d in dailyUsageLogs)
            allPeriodKeys.Add(FormatPeriodKey(d.DateTime, groupBy));
        foreach (var r in data.ReadingLogs)
            allPeriodKeys.Add(FormatPeriodKey(r.CreatedAt, groupBy));

        var activityByTime = allPeriodKeys
            .OrderBy(k => k)
            .Select(period =>
            {
                int newP = data.Parents.Count(p => p.CreatedAt >= from && p.CreatedAt <= to && FormatPeriodKey(p.CreatedAt, groupBy) == period);
                int newC = data.Children.Count(c => c.CreatedAt >= from && c.CreatedAt <= to && FormatPeriodKey(c.CreatedAt, groupBy) == period);

                var activeChildIds = dailyUsageLogs
                    .Where(d => FormatPeriodKey(d.DateTime, groupBy) == period)
                    .Select(d => d.ChildProfileId)
                    .Union(data.ReadingLogs.Where(r => FormatPeriodKey(r.CreatedAt, groupBy) == period).Select(r => r.ChildProfileId))
                    .Distinct()
                    .ToList();

                var activeAllIds = data.Users
                    .Where(u => u.LastLoginAt.HasValue && u.LastLoginAt.Value >= from && u.LastLoginAt.Value <= to && FormatPeriodKey(u.LastLoginAt.Value, groupBy) == period)
                    .Select(u => u.Id)
                    .Union(activeChildIds)
                    .Distinct()
                    .Count();

                return new UserActivityByPeriodDto
                {
                    Period = period,
                    NewParentsCount = newP,
                    NewChildrenCount = newC,
                    ActiveChildrenCount = activeChildIds.Count,
                    ActiveUsersCount = Math.Max(activeAllIds, newP + newC)
                };
            })
            .ToList();

        return new DashboardUsersDto
        {
            FromDate = from,
            ToDate = to,
            GroupBy = groupBy,
            TotalUsers = data.Users.Count,
            TotalParents = data.Parents.Count,
            TotalChildren = data.Children.Count,
            NewParentsInPeriod = newParentsInPeriod,
            NewChildrenInPeriod = newChildrenInPeriod,
            ActiveUsersInPeriod = activeUserIdsInPeriod.Count,
            UsersByRole = roleCounts,
            ActivityByTime = activityByTime
        };
    }

    // =========================================================================
    // 5. GET /stories — Truyện
    // =========================================================================
    public async Task<DashboardStoriesDto> GetStoriesAsync(int topLimit = 10)
    {
        if (topLimit <= 0) topLimit = 10;

        var data = await _unitOfWork.AdminDashboardRepository.GetStoriesDataAsync();

        var storiesByTheme = data.Themes.Select(theme =>
        {
            var themeTemplates = data.StoryTemplates.Where(s => s.EducationThemeId == theme.Id).ToList();
            var themeTemplateIds = themeTemplates.Select(s => s.Id).ToHashSet();
            int personalizedCount = data.GeneratedStories.Count(g => themeTemplateIds.Contains(g.StoryId));

            return new StoryByThemeItemDto
            {
                EducationThemeId = theme.Id,
                ThemeNameVi = theme.NameVi,
                ThemeNameEn = theme.NameEn,
                TotalTemplatesCount = themeTemplates.Count,
                PublishedTemplatesCount = themeTemplates.Count(s => s.Status == CommonStatus.Active),
                PersonalizedStoriesCount = personalizedCount
            };
        }).ToList();

        var genStoryToTemplateMap = data.GeneratedStories.ToDictionary(g => g.Id, g => g.StoryId);
        var themeNameMap = data.Themes.ToDictionary(t => t.Id, t => t.NameVi);

        var mostReadStories = data.StoryTemplates
            .Select(st =>
            {
                var stReadings = data.ReadingLogs
                    .Where(r => genStoryToTemplateMap.TryGetValue(r.GeneratedStoryId, out var stId) && stId == st.Id)
                    .ToList();

                return new TopReadStoryItemDto
                {
                    StoryTemplateId = st.Id,
                    Title = st.Title,
                    CoverImageUrl = st.CoverImageUrl,
                    ThemeNameVi = themeNameMap.TryGetValue(st.EducationThemeId, out var tName) ? tName : string.Empty,
                    TotalReadingSessions = stReadings.Count,
                    CompletedReadingSessions = stReadings.Count(r => r.IsCompleted),
                    UniqueChildrenReaders = stReadings.Select(r => r.ChildProfileId).Distinct().Count(),
                    TotalReadDurationSeconds = stReadings.Sum(r => r.ReadDurationSeconds)
                };
            })
            .OrderByDescending(x => x.TotalReadingSessions)
            .ThenByDescending(x => x.CompletedReadingSessions)
            .ThenBy(x => x.Title)
            .Take(topLimit)
            .ToList();

        return new DashboardStoriesDto
        {
            TotalStoryTemplates = data.StoryTemplates.Count,
            PublishedStoryTemplates = data.StoryTemplates.Count(s => s.Status == CommonStatus.Active),
            DraftOrPendingStoryTemplates = data.StoryTemplates.Count(s => s.Status == CommonStatus.Draft || s.Status == CommonStatus.Pending),
            InactiveStoryTemplates = data.StoryTemplates.Count(s => s.Status == CommonStatus.Inactive || s.Status == CommonStatus.Archived),
            TotalPersonalizedStories = data.GeneratedStories.Count,
            CompletedPersonalizedStories = data.GeneratedStories.Count(g => g.Status == GeneratedStoryStatus.Completed),
            InProgressPersonalizedStories = data.GeneratedStories.Count(g => g.Status == GeneratedStoryStatus.InProgress),
            StoriesByTheme = storiesByTheme,
            MostReadStories = mostReadStories
        };
    }

    // =========================================================================
    // 6. GET /reading — Hoạt động đọc
    // =========================================================================
    public async Task<DashboardReadingDto> GetReadingAsync(DashboardFilterDto filter)
    {
        var (from, to, _, _, groupBy) = ResolveDateRange(filter);

        var data = await _unitOfWork.AdminDashboardRepository.GetReadingDataAsync(from, to);

        int totalSessions = data.ReadingLogs.Count;
        int completedSessions = data.ReadingLogs.Count(r => r.IsCompleted);
        int participatingChildren = data.ReadingLogs.Select(r => r.ChildProfileId).Distinct().Count();
        int totalDurationSeconds = data.ReadingLogs.Sum(r => r.ReadDurationSeconds);

        double completionRate = totalSessions > 0
            ? Math.Round(((double)completedSessions / totalSessions) * 100, 1)
            : 0.0;

        int totalQuizzes = data.QuizAnswers.Count;
        int correctQuizzes = data.QuizAnswers.Count(q => q.IsCorrect);
        double quizAccuracy = totalQuizzes > 0
            ? Math.Round(((double)correctQuizzes / totalQuizzes) * 100, 1)
            : 0.0;

        var periodKeys = data.ReadingLogs.Select(r => FormatPeriodKey(r.CreatedAt, groupBy))
            .Union(data.QuizAnswers.Select(q => FormatPeriodKey(q.CreatedAt, groupBy)))
            .Distinct()
            .OrderBy(k => k)
            .ToList();

        var readingByTime = periodKeys.Select(period =>
        {
            var pLogs = data.ReadingLogs.Where(r => FormatPeriodKey(r.CreatedAt, groupBy) == period).ToList();
            var pQuizzes = data.QuizAnswers.Where(q => FormatPeriodKey(q.CreatedAt, groupBy) == period).ToList();

            int pTotal = pLogs.Count;
            int pCompleted = pLogs.Count(r => r.IsCompleted);
            int pQTotal = pQuizzes.Count;
            int pQCorrect = pQuizzes.Count(q => q.IsCorrect);

            return new ReadingByPeriodItemDto
            {
                Period = period,
                TotalSessions = pTotal,
                CompletedSessions = pCompleted,
                ParticipatingChildrenCount = pLogs.Select(r => r.ChildProfileId).Distinct().Count(),
                ReadDurationSeconds = pLogs.Sum(r => r.ReadDurationSeconds),
                CompletionRatePercentage = pTotal > 0 ? Math.Round(((double)pCompleted / pTotal) * 100, 1) : 0.0,
                TotalQuizAnswers = pQTotal,
                CorrectQuizAnswers = pQCorrect,
                QuizAccuracyPercentage = pQTotal > 0 ? Math.Round(((double)pQCorrect / pQTotal) * 100, 1) : 0.0
            };
        }).ToList();

        return new DashboardReadingDto
        {
            FromDate = from,
            ToDate = to,
            GroupBy = groupBy,
            TotalReadingSessions = totalSessions,
            CompletedReadingSessions = completedSessions,
            ParticipatingChildrenCount = participatingChildren,
            TotalReadDurationSeconds = totalDurationSeconds,
            TotalReadDurationMinutes = Math.Round(totalDurationSeconds / 60.0, 1),
            CompletionRatePercentage = completionRate,
            TotalQuizAnswers = totalQuizzes,
            CorrectQuizAnswers = correctQuizzes,
            QuizAccuracyPercentage = quizAccuracy,
            ReadingByTime = readingByTime
        };
    }

    // =========================================================================
    // 7. GET /ai-credits — AI và credit
    // =========================================================================
    public async Task<DashboardAiCreditsDto> GetAiCreditsAsync(DashboardFilterDto filter)
    {
        var (from, to, _, _, groupBy) = ResolveDateRange(filter);

        var data = await _unitOfWork.AdminDashboardRepository.GetAiCreditsDataAsync(from, to);

        var featureNameMap = data.CreditCosts.ToDictionary(c => c.FeatureKey, c => c.FeatureNameVi, StringComparer.OrdinalIgnoreCase);

        int totalCreditsGranted = data.CreditLogs.Where(c => c.ActionType == ActionType.TopUp).Sum(c => c.Amount);
        int totalCreditsUsed = data.CreditLogs.Where(c => c.ActionType == ActionType.Spend).Sum(c => c.Amount);
        int totalCreditsRefunded = data.CreditLogs.Where(c => c.ActionType == ActionType.Refund).Sum(c => c.Amount);

        var creditsByFeature = data.CreditLogs
            .Where(c => c.ActionType == ActionType.Spend)
            .GroupBy(c => string.IsNullOrWhiteSpace(c.FeatureKey) ? "Other" : c.FeatureKey)
            .Select(g => new CreditByFeatureItemDto
            {
                FeatureKey = g.Key,
                FeatureNameVi = featureNameMap.TryGetValue(g.Key, out var fName) ? fName : g.Key,
                TotalCreditsUsed = g.Sum(x => x.Amount),
                TransactionsCount = g.Count()
            })
            .OrderByDescending(x => x.TotalCreditsUsed)
            .ToList();

        // Đảm bảo hiển thị đủ danh mục tính năng từ CreditCosts ngay cả khi kỳ này chưa phát sinh giao dịch
        foreach (var cc in data.CreditCosts)
        {
            if (!creditsByFeature.Any(f => string.Equals(f.FeatureKey, cc.FeatureKey, StringComparison.OrdinalIgnoreCase)))
            {
                creditsByFeature.Add(new CreditByFeatureItemDto
                {
                    FeatureKey = cc.FeatureKey,
                    FeatureNameVi = cc.FeatureNameVi,
                    TotalCreditsUsed = 0,
                    TransactionsCount = 0
                });
            }
        }

        var periodKeys = data.AiGenerations.Select(a => FormatPeriodKey(a.CreatedAt, groupBy))
            .Union(data.AiUsageLogs.Select(a => FormatPeriodKey(a.CreatedAt, groupBy)))
            .Union(data.CreditLogs.Select(c => FormatPeriodKey(c.CreatedAt, groupBy)))
            .Distinct()
            .OrderBy(k => k)
            .ToList();

        var aiCreditsByTime = periodKeys.Select(period =>
        {
            var pGen = data.AiGenerations.Where(a => FormatPeriodKey(a.CreatedAt, groupBy) == period).ToList();
            var pUsage = data.AiUsageLogs.Where(a => FormatPeriodKey(a.CreatedAt, groupBy) == period).ToList();
            var pCredits = data.CreditLogs.Where(c => FormatPeriodKey(c.CreatedAt, groupBy) == period).ToList();

            return new AiCreditByPeriodItemDto
            {
                Period = period,
                SuccessfulAiGenerations = pGen.Count(a => a.AIGenStatus == AIGenStatus.Success),
                AiCostAmount = Math.Round(pUsage.Sum(a => (double)a.CostAmount), 2),
                CreditsGranted = pCredits.Where(c => c.ActionType == ActionType.TopUp).Sum(c => c.Amount),
                CreditsUsed = pCredits.Where(c => c.ActionType == ActionType.Spend).Sum(c => c.Amount)
            };
        }).ToList();

        return new DashboardAiCreditsDto
        {
            FromDate = from,
            ToDate = to,
            GroupBy = groupBy,
            TotalAiGenerations = data.AiGenerations.Count,
            SuccessfulAiCharacterGenerations = data.AiGenerations.Count(a => a.AIGenStatus == AIGenStatus.Success),
            FailedAiCharacterGenerations = data.AiGenerations.Count(a => a.AIGenStatus == AIGenStatus.Failed),
            TotalAiCostAmount = Math.Round(data.AiUsageLogs.Sum(a => (double)a.CostAmount), 2),
            TotalAiTokensUsed = data.AiUsageLogs.Sum(a => a.TokenUsed),
            TotalCreditsGranted = totalCreditsGranted,
            TotalCreditsUsed = totalCreditsUsed,
            TotalCreditsRefunded = totalCreditsRefunded,
            CreditsByFeature = creditsByFeature,
            AiCreditsByTime = aiCreditsByTime
        };
    }

    // =========================================================================
    // 8. GET /moderation — Kiểm duyệt
    // =========================================================================
    public async Task<DashboardModerationDto> GetModerationAsync()
    {
        var data = await _unitOfWork.AdminDashboardRepository.GetModerationDataAsync();

        int pendingReports = data.ContentReports.Count(r => r.Status == ContentReportStatus.Pending);
        int processingReports = data.ContentReports.Count(r => r.Status == ContentReportStatus.Processing);
        int resolvedReports = data.ContentReports.Count(r => r.Status == ContentReportStatus.Resolve);
        int dismissedReports = data.ContentReports.Count(r => r.Status == ContentReportStatus.Dismissed);

        var reportsByStatus = Enum.GetValues<ContentReportStatus>()
            .Select(st => new ReportStatusBreakdownDto
            {
                Status = st.ToString(),
                Count = data.ContentReports.Count(r => r.Status == st)
            })
            .ToList();

        var reportsByTarget = Enum.GetValues<ReportTargetType>()
            .Select(tt => new ReportTargetBreakdownDto
            {
                TargetType = tt.ToString(),
                Count = data.ContentReports.Count(r => r.TargetType == tt)
            })
            .ToList();

        return new DashboardModerationDto
        {
            TotalContentReports = data.ContentReports.Count,
            PendingReportsCount = pendingReports,
            ProcessingReportsCount = processingReports,
            ResolvedReportsCount = resolvedReports,
            DismissedReportsCount = dismissedReports,
            TotalHandledReportsCount = resolvedReports + dismissedReports,
            TotalRestrictedKeywords = data.RestrictedKeywordStatuses.Count,
            PendingRestrictedKeywordsCount = data.RestrictedKeywordStatuses.Count(s => s == CommonStatus.Draft || s == CommonStatus.Pending),
            ActiveRestrictedKeywordsCount = data.RestrictedKeywordStatuses.Count(s => s == CommonStatus.Active),
            TotalProhibitedThemes = data.ProhibitedThemeStatuses.Count,
            PendingProhibitedThemesCount = data.ProhibitedThemeStatuses.Count(s => s == CommonStatus.Draft || s == CommonStatus.Pending),
            ActiveProhibitedThemesCount = data.ProhibitedThemeStatuses.Count(s => s == CommonStatus.Active),
            TotalPendingCharactersApprovalCount = data.PendingCharactersApprovalCount,
            ReportsByStatus = reportsByStatus,
            ReportsByTargetType = reportsByTarget
        };
    }

    // =========================================================================
    // HELPERS
    // =========================================================================
    private static (DateTime From, DateTime To, DateTime PrevFrom, DateTime PrevTo, string GroupBy) ResolveDateRange(DashboardFilterDto? filter)
    {
        var now = DateTime.UtcNow.AddHours(7);
        var rawTo = filter?.ToDate?.Date.AddDays(1).AddTicks(-1) ?? now.Date.AddDays(1).AddTicks(-1);
        var rawFrom = filter?.FromDate?.Date ?? rawTo.Date.AddDays(-29);

        var to = DateTime.SpecifyKind(rawTo, DateTimeKind.Utc);
        var from = DateTime.SpecifyKind(rawFrom, DateTimeKind.Utc);

        if (from > to)
        {
            (from, to) = (DateTime.SpecifyKind(to.Date, DateTimeKind.Utc), DateTime.SpecifyKind(from.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc));
        }

        var span = to - from;
        var prevTo = DateTime.SpecifyKind(from.AddTicks(-1), DateTimeKind.Utc);
        var prevFrom = DateTime.SpecifyKind(prevTo - span, DateTimeKind.Utc);

        var groupBy = string.Equals(filter?.GroupBy, "month", StringComparison.OrdinalIgnoreCase)
            ? "month"
            : "day";

        return (from, to, prevFrom, prevTo, groupBy);
    }

    private static string FormatPeriodKey(DateTime dt, string groupBy)
    {
        return groupBy == "month"
            ? dt.ToString("yyyy-MM")
            : dt.ToString("yyyy-MM-dd");
    }

    private static MetricComparisonDto<decimal> BuildComparison(decimal current, decimal previous, decimal totalAllTime)
    {
        double growth = previous > 0
            ? Math.Round((double)((current - previous) / previous) * 100, 1)
            : (current > 0 ? 100.0 : 0.0);

        return new MetricComparisonDto<decimal>
        {
            CurrentPeriod = current,
            PreviousPeriod = previous,
            TotalAllTime = totalAllTime,
            GrowthPercentage = growth
        };
    }

    private static MetricComparisonDto<int> BuildComparison(int current, int previous, int totalAllTime)
    {
        double growth = previous > 0
            ? Math.Round(((double)(current - previous) / previous) * 100, 1)
            : (current > 0 ? 100.0 : 0.0);

        return new MetricComparisonDto<int>
        {
            CurrentPeriod = current,
            PreviousPeriod = previous,
            TotalAllTime = totalAllTime,
            GrowthPercentage = growth
        };
    }
}
