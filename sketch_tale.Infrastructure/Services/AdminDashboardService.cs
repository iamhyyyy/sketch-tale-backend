using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Enums;
using sketch_tale.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Infrastructure.Services;

public class AdminDashboardService : IAdminDashboardService
{
    private readonly AppDbContext _context;
    private static readonly Guid FreePlanId = Guid.Parse("66666666-6666-6666-6666-666666666666");

    public AdminDashboardService(AppDbContext context)
    {
        _context = context;
    }

    // =========================================================================
    // 1. GET /overview — Tổng quan
    // =========================================================================
    public async Task<DashboardOverviewDto> GetOverviewAsync(DashboardFilterDto filter)
    {
        var (from, to, prevFrom, prevTo, _) = ResolveDateRange(filter);

        // 1. Doanh thu (PaymentTransactions với Status == Success)
        var allSuccessPayments = await _context.PaymentTransactions
            .AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Success)
            .Select(p => new { p.Amount, EffectiveDate = p.PayDate ?? p.CreatedAt, p.ParentProfileId })
            .ToListAsync();

        decimal totalRevenueAllTime = allSuccessPayments.Sum(p => p.Amount);
        decimal currentRevenue = allSuccessPayments.Where(p => p.EffectiveDate >= from && p.EffectiveDate <= to).Sum(p => p.Amount);
        decimal prevRevenue = allSuccessPayments.Where(p => p.EffectiveDate >= prevFrom && p.EffectiveDate < prevTo).Sum(p => p.Amount);

        // 2. Số phụ huynh
        var allParents = await _context.ParentProfiles
            .AsNoTracking()
            .Select(p => new { p.Id, p.CreatedAt, p.SubscriptionPlanId })
            .ToListAsync();

        int totalParentsAllTime = allParents.Count;
        int currentParents = allParents.Count(p => p.CreatedAt >= from && p.CreatedAt <= to);
        int prevParents = allParents.Count(p => p.CreatedAt >= prevFrom && p.CreatedAt < prevTo);

        // 3. Số trẻ
        var allChildren = await _context.ChildProfiles
            .AsNoTracking()
            .Select(c => new { c.Id, c.CreatedAt })
            .ToListAsync();

        int totalChildrenAllTime = allChildren.Count;
        int currentChildren = allChildren.Count(c => c.CreatedAt >= from && c.CreatedAt <= to);
        int prevChildren = allChildren.Count(c => c.CreatedAt >= prevFrom && c.CreatedAt < prevTo);

        // 4. Số phụ huynh dùng gói trả phí
        var allPaidSubscriptions = await _context.Subscriptions
            .AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.SubscriptionPlanId != FreePlanId && s.Plan.Price > 0 &&
                        (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Expired))
            .Select(s => new { s.ParentProfileId, s.StartDate, s.Status })
            .ToListAsync();

        var paidParentIdsFromProfile = allParents
            .Where(p => p.SubscriptionPlanId != FreePlanId)
            .Select(p => p.Id)
            .ToHashSet();

        foreach (var sub in allPaidSubscriptions.Where(s => s.Status == SubscriptionStatus.Active))
        {
            paidParentIdsFromProfile.Add(sub.ParentProfileId);
        }

        int totalPaidParentsAllTime = paidParentIdsFromProfile.Count;
        int currentPaidParents = allPaidSubscriptions
            .Where(s => s.StartDate >= from && s.StartDate <= to)
            .Select(s => s.ParentProfileId)
            .Union(allSuccessPayments.Where(p => p.EffectiveDate >= from && p.EffectiveDate <= to && p.Amount > 0).Select(p => p.ParentProfileId))
            .Distinct()
            .Count();

        int prevPaidParents = allPaidSubscriptions
            .Where(s => s.StartDate >= prevFrom && s.StartDate < prevTo)
            .Select(s => s.ParentProfileId)
            .Union(allSuccessPayments.Where(p => p.EffectiveDate >= prevFrom && p.EffectiveDate < prevTo && p.Amount > 0).Select(p => p.ParentProfileId))
            .Distinct()
            .Count();

        // 5. Số truyện (StoryTemplates + GeneratedStories)
        var storyTemplateDates = await _context.StoryTemplates
            .AsNoTracking()
            .Select(s => s.CreatedAt)
            .ToListAsync();

        var generatedStoryDates = await _context.GeneratedStories
            .AsNoTracking()
            .Select(g => g.CreatedAt)
            .ToListAsync();

        int totalStoriesAllTime = storyTemplateDates.Count + generatedStoryDates.Count;
        int currentStories = storyTemplateDates.Count(d => d >= from && d <= to) + generatedStoryDates.Count(d => d >= from && d <= to);
        int prevStories = storyTemplateDates.Count(d => d >= prevFrom && d < prevTo) + generatedStoryDates.Count(d => d >= prevFrom && d < prevTo);

        // 6. Lượt đọc (ReadingLogs)
        var readingLogDates = await _context.ReadingLogs
            .AsNoTracking()
            .Select(r => r.CreatedAt)
            .ToListAsync();

        int totalReadingsAllTime = readingLogDates.Count;
        int currentReadings = readingLogDates.Count(d => d >= from && d <= to);
        int prevReadings = readingLogDates.Count(d => d >= prevFrom && d < prevTo);

        // 7. Credit đã sử dụng (CreditTransactionLogs với ActionType == Spend)
        var spentCredits = await _context.CreditTransactionLogs
            .AsNoTracking()
            .Where(c => c.ActionType == ActionType.Spend)
            .Select(c => new { c.Amount, c.CreatedAt })
            .ToListAsync();

        int totalCreditsUsedAllTime = spentCredits.Sum(c => c.Amount);
        int currentCreditsUsed = spentCredits.Where(c => c.CreatedAt >= from && c.CreatedAt <= to).Sum(c => c.Amount);
        int prevCreditsUsed = spentCredits.Where(c => c.CreatedAt >= prevFrom && c.CreatedAt < prevTo).Sum(c => c.Amount);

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

        var plans = await _context.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(p => p.Price)
            .ToListAsync();

        var payments = await _context.PaymentTransactions
            .AsNoTracking()
            .Include(p => p.Subscription)
            .Where(p => p.Status == PaymentStatus.Success)
            .ToListAsync();

        var filteredPayments = payments
            .Select(p => new
            {
                Transaction = p,
                EffectiveDate = p.PayDate ?? p.CreatedAt,
                PlanId = p.Subscription?.SubscriptionPlanId ?? Guid.Empty
            })
            .Where(x => x.EffectiveDate >= from && x.EffectiveDate <= to)
            .ToList();

        var revenueByTime = filteredPayments
            .GroupBy(x => FormatPeriodKey(x.EffectiveDate, groupBy))
            .OrderBy(g => g.Key)
            .Select(g => new RevenueByPeriodItemDto
            {
                Period = g.Key,
                Revenue = g.Sum(x => x.Transaction.Amount),
                TransactionsCount = g.Count(),
                PayingParentsCount = g.Select(x => x.Transaction.ParentProfileId).Distinct().Count()
            })
            .ToList();

        var revenueByPlan = plans.Select(plan =>
        {
            var planTxs = filteredPayments.Where(x => x.PlanId == plan.Id).ToList();
            return new RevenueByPlanItemDto
            {
                SubscriptionPlanId = plan.Id,
                PlanCode = plan.Code,
                PlanName = plan.Name,
                PlanPrice = plan.Price,
                TotalRevenue = planTxs.Sum(x => x.Transaction.Amount),
                TransactionsCount = planTxs.Count,
                PayingParentsCount = planTxs.Select(x => x.Transaction.ParentProfileId).Distinct().Count()
            };
        }).ToList();

        return new DashboardRevenueDto
        {
            FromDate = from,
            ToDate = to,
            GroupBy = groupBy,
            TotalRevenue = filteredPayments.Sum(x => x.Transaction.Amount),
            TotalSuccessfulTransactions = filteredPayments.Count,
            TotalPayingParents = filteredPayments.Select(x => x.Transaction.ParentProfileId).Distinct().Count(),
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

        var plans = await _context.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(p => p.Price)
            .ToListAsync();

        var parentProfiles = await _context.ParentProfiles
            .AsNoTracking()
            .Select(p => new { p.Id, p.SubscriptionPlanId })
            .ToListAsync();

        var allSubscriptions = await _context.Subscriptions
            .AsNoTracking()
            .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Expired)
            .OrderBy(s => s.StartDate)
            .ToListAsync();

        // Xác định lượt mua đầu tiên của từng phụ huynh cho các gói trả phí để phân biệt Mua mới vs Mua tiếp (Gia hạn)
        var firstPaidSubIdByParent = allSubscriptions
            .Where(s => s.SubscriptionPlanId != FreePlanId)
            .GroupBy(s => s.ParentProfileId)
            .ToDictionary(g => g.Key, g => g.OrderBy(s => s.StartDate).First().Id);

        var subsInPeriod = allSubscriptions
            .Where(s => s.StartDate >= from && s.StartDate <= to)
            .ToList();

        var planBreakdown = new List<PlanSubscriptionStatDto>();
        int totalNewPurchases = 0;
        int totalRenewals = 0;

        foreach (var plan in plans)
        {
            int activeParentsOnPlan = parentProfiles.Count(p => p.SubscriptionPlanId == plan.Id);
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

        int activePaidParents = parentProfiles.Count(p => p.SubscriptionPlanId != FreePlanId);

        return new DashboardSubscriptionsDto
        {
            FromDate = from,
            ToDate = to,
            TotalParents = parentProfiles.Count,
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

        var users = await _context.Users
            .AsNoTracking()
            .Select(u => new { u.Id, u.CreatedAt, u.LastLoginAt })
            .ToListAsync();

        var roles = await _context.Roles.AsNoTracking().ToListAsync();
        var userRoles = await _context.UserRoles.AsNoTracking().ToListAsync();

        var roleCounts = roles.Select(r => new RoleUserCountDto
        {
            RoleName = r.Name ?? string.Empty,
            UserCount = userRoles.Count(ur => ur.RoleId == r.Id)
        }).ToList();

        var parents = await _context.ParentProfiles
            .AsNoTracking()
            .Select(p => new { p.Id, p.CreatedAt })
            .ToListAsync();

        var children = await _context.ChildProfiles
            .AsNoTracking()
            .Select(c => new { c.Id, c.CreatedAt })
            .ToListAsync();

        var fromDateOnly = DateOnly.FromDateTime(from);
        var toDateOnly = DateOnly.FromDateTime(to);

        var dailyUsageRaw = await _context.ChildDailyUsageLogs
            .AsNoTracking()
            .Where(d => d.LogDate >= fromDateOnly && d.LogDate <= toDateOnly)
            .Select(d => new { d.ChildProfileId, d.LogDate })
            .ToListAsync();

        var dailyUsageLogs = dailyUsageRaw
            .Select(d => new { d.ChildProfileId, DateTime = d.LogDate.ToDateTime(TimeOnly.MinValue) })
            .ToList();

        var readingLogs = await _context.ReadingLogs
            .AsNoTracking()
            .Where(r => r.CreatedAt >= from && r.CreatedAt <= to)
            .Select(r => new { r.ChildProfileId, r.CreatedAt })
            .ToListAsync();

        int newParentsInPeriod = parents.Count(p => p.CreatedAt >= from && p.CreatedAt <= to);
        int newChildrenInPeriod = children.Count(c => c.CreatedAt >= from && c.CreatedAt <= to);

        var activeUserIdsInPeriod = users
            .Where(u => (u.LastLoginAt.HasValue && u.LastLoginAt.Value >= from && u.LastLoginAt.Value <= to)
                        || (u.CreatedAt >= from && u.CreatedAt <= to))
            .Select(u => u.Id)
            .Union(dailyUsageLogs.Select(d => d.ChildProfileId))
            .Union(readingLogs.Select(r => r.ChildProfileId))
            .Distinct()
            .ToList();

        var allPeriodKeys = new HashSet<string>();
        foreach (var p in parents.Where(p => p.CreatedAt >= from && p.CreatedAt <= to))
            allPeriodKeys.Add(FormatPeriodKey(p.CreatedAt, groupBy));
        foreach (var c in children.Where(c => c.CreatedAt >= from && c.CreatedAt <= to))
            allPeriodKeys.Add(FormatPeriodKey(c.CreatedAt, groupBy));
        foreach (var u in users.Where(u => u.LastLoginAt.HasValue && u.LastLoginAt.Value >= from && u.LastLoginAt.Value <= to))
            allPeriodKeys.Add(FormatPeriodKey(u.LastLoginAt!.Value, groupBy));
        foreach (var d in dailyUsageLogs)
            allPeriodKeys.Add(FormatPeriodKey(d.DateTime, groupBy));
        foreach (var r in readingLogs)
            allPeriodKeys.Add(FormatPeriodKey(r.CreatedAt, groupBy));

        var activityByTime = allPeriodKeys
            .OrderBy(k => k)
            .Select(period =>
            {
                int newP = parents.Count(p => p.CreatedAt >= from && p.CreatedAt <= to && FormatPeriodKey(p.CreatedAt, groupBy) == period);
                int newC = children.Count(c => c.CreatedAt >= from && c.CreatedAt <= to && FormatPeriodKey(c.CreatedAt, groupBy) == period);

                var activeChildIds = dailyUsageLogs
                    .Where(d => FormatPeriodKey(d.DateTime, groupBy) == period)
                    .Select(d => d.ChildProfileId)
                    .Union(readingLogs.Where(r => FormatPeriodKey(r.CreatedAt, groupBy) == period).Select(r => r.ChildProfileId))
                    .Distinct()
                    .ToList();

                var activeAllIds = users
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
            TotalUsers = users.Count,
            TotalParents = parents.Count,
            TotalChildren = children.Count,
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

        var themes = await _context.EducationThemes
            .AsNoTracking()
            .OrderBy(t => t.NameVi)
            .Select(t => new
            {
                t.Id,
                t.NameVi,
                t.NameEn
            })
            .ToListAsync();

        // Project các cột cần thiết của StoryTemplates để tránh phụ thuộc vào shadow foreign key
        var storyTemplates = await _context.StoryTemplates
            .AsNoTracking()
            .Select(s => new
            {
                s.Id,
                s.EducationThemeId,
                s.Title,
                s.CoverImageUrl,
                s.Status
            })
            .ToListAsync();

        var generatedStories = await _context.GeneratedStories
            .AsNoTracking()
            .Select(g => new
            {
                g.Id,
                g.ChildProfileId,
                g.StoryTemplateId,
                g.Status
            })
            .ToListAsync();

        var readingLogs = await _context.ReadingLogs
            .AsNoTracking()
            .Select(r => new
            {
                r.Id,
                r.ChildProfileId,
                r.GeneratedStoryId,
                r.IsCompleted,
                r.ReadDurationSeconds
            })
            .ToListAsync();

        var storiesByTheme = themes.Select(theme =>
        {
            var themeTemplates = storyTemplates.Where(s => s.EducationThemeId == theme.Id).ToList();
            var themeTemplateIds = themeTemplates.Select(s => s.Id).ToHashSet();
            int personalizedCount = generatedStories.Count(g => themeTemplateIds.Contains(g.StoryTemplateId));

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

        var genStoryToTemplateMap = generatedStories.ToDictionary(g => g.Id, g => g.StoryTemplateId);
        var themeNameMap = themes.ToDictionary(t => t.Id, t => t.NameVi);

        var mostReadStories = storyTemplates
            .Select(st =>
            {
                var stReadings = readingLogs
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
            TotalStoryTemplates = storyTemplates.Count,
            PublishedStoryTemplates = storyTemplates.Count(s => s.Status == CommonStatus.Active),
            DraftOrPendingStoryTemplates = storyTemplates.Count(s => s.Status == CommonStatus.Draft || s.Status == CommonStatus.Pending),
            InactiveStoryTemplates = storyTemplates.Count(s => s.Status == CommonStatus.Inactive || s.Status == CommonStatus.Archived),
            TotalPersonalizedStories = generatedStories.Count,
            CompletedPersonalizedStories = generatedStories.Count(g => g.Status == GeneratedStoryStatus.Completed),
            InProgressPersonalizedStories = generatedStories.Count(g => g.Status == GeneratedStoryStatus.InProgress),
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

        var readingLogs = await _context.ReadingLogs
            .AsNoTracking()
            .Where(r => r.CreatedAt >= from && r.CreatedAt <= to)
            .Select(r => new
            {
                r.Id,
                r.ChildProfileId,
                r.IsCompleted,
                r.ReadDurationSeconds,
                r.CreatedAt
            })
            .ToListAsync();

        var quizAnswers = await _context.ChildQuizAnswers
            .AsNoTracking()
            .Where(q => q.CreatedAt >= from && q.CreatedAt <= to)
            .Select(q => new
            {
                q.Id,
                q.ReadingLogId,
                q.IsCorrect,
                q.CreatedAt
            })
            .ToListAsync();

        int totalSessions = readingLogs.Count;
        int completedSessions = readingLogs.Count(r => r.IsCompleted);
        int participatingChildren = readingLogs.Select(r => r.ChildProfileId).Distinct().Count();
        int totalDurationSeconds = readingLogs.Sum(r => r.ReadDurationSeconds);

        double completionRate = totalSessions > 0
            ? Math.Round(((double)completedSessions / totalSessions) * 100, 1)
            : 0.0;

        int totalQuizzes = quizAnswers.Count;
        int correctQuizzes = quizAnswers.Count(q => q.IsCorrect);
        double quizAccuracy = totalQuizzes > 0
            ? Math.Round(((double)correctQuizzes / totalQuizzes) * 100, 1)
            : 0.0;

        var periodKeys = readingLogs.Select(r => FormatPeriodKey(r.CreatedAt, groupBy))
            .Union(quizAnswers.Select(q => FormatPeriodKey(q.CreatedAt, groupBy)))
            .Distinct()
            .OrderBy(k => k)
            .ToList();

        var readingByTime = periodKeys.Select(period =>
        {
            var pLogs = readingLogs.Where(r => FormatPeriodKey(r.CreatedAt, groupBy) == period).ToList();
            var pQuizzes = quizAnswers.Where(q => FormatPeriodKey(q.CreatedAt, groupBy) == period).ToList();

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

        var aiGenerations = await _context.AICharacterGenerates
            .AsNoTracking()
            .Where(a => a.CreatedAt >= from && a.CreatedAt <= to)
            .Select(a => new { a.Id, a.AIGenStatus, a.CreatedAt })
            .ToListAsync();

        var aiUsageLogs = await _context.AIUsageLogs
            .AsNoTracking()
            .Where(a => a.CreatedAt >= from && a.CreatedAt <= to)
            .Select(a => new { a.ActionType, a.TokenUsed, a.CostAmount, a.CreatedAt })
            .ToListAsync();

        var creditLogs = await _context.CreditTransactionLogs
            .AsNoTracking()
            .Where(c => c.CreatedAt >= from && c.CreatedAt <= to)
            .Select(c => new { c.ActionType, c.FeatureKey, c.Amount, c.CreatedAt })
            .ToListAsync();

        var creditCosts = await _context.CreditCosts
            .AsNoTracking()
            .ToListAsync();

        var featureNameMap = creditCosts.ToDictionary(c => c.FeatureKey, c => c.FeatureNameVi, StringComparer.OrdinalIgnoreCase);

        int totalCreditsGranted = creditLogs.Where(c => c.ActionType == ActionType.TopUp).Sum(c => c.Amount);
        int totalCreditsUsed = creditLogs.Where(c => c.ActionType == ActionType.Spend).Sum(c => c.Amount);
        int totalCreditsRefunded = creditLogs.Where(c => c.ActionType == ActionType.Refund).Sum(c => c.Amount);

        var creditsByFeature = creditLogs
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
        foreach (var cc in creditCosts)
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

        var periodKeys = aiGenerations.Select(a => FormatPeriodKey(a.CreatedAt, groupBy))
            .Union(aiUsageLogs.Select(a => FormatPeriodKey(a.CreatedAt, groupBy)))
            .Union(creditLogs.Select(c => FormatPeriodKey(c.CreatedAt, groupBy)))
            .Distinct()
            .OrderBy(k => k)
            .ToList();

        var aiCreditsByTime = periodKeys.Select(period =>
        {
            var pGen = aiGenerations.Where(a => FormatPeriodKey(a.CreatedAt, groupBy) == period).ToList();
            var pUsage = aiUsageLogs.Where(a => FormatPeriodKey(a.CreatedAt, groupBy) == period).ToList();
            var pCredits = creditLogs.Where(c => FormatPeriodKey(c.CreatedAt, groupBy) == period).ToList();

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
            TotalAiGenerations = aiGenerations.Count,
            SuccessfulAiCharacterGenerations = aiGenerations.Count(a => a.AIGenStatus == AIGenStatus.Success),
            FailedAiCharacterGenerations = aiGenerations.Count(a => a.AIGenStatus == AIGenStatus.Failed),
            TotalAiCostAmount = Math.Round(aiUsageLogs.Sum(a => (double)a.CostAmount), 2),
            TotalAiTokensUsed = aiUsageLogs.Sum(a => a.TokenUsed),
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
        var contentReports = await _context.ContentReports
            .AsNoTracking()
            .Select(r => new { r.Status, r.TargetType })
            .ToListAsync();

        var restrictedKeywords = await _context.RestrictedKeywords
            .AsNoTracking()
            .Select(k => k.Status)
            .ToListAsync();

        var prohibitedThemes = await _context.ProhibitedThemes
            .AsNoTracking()
            .Select(t => t.Status)
            .ToListAsync();

        int pendingCharactersApproval = await _context.Characters
            .AsNoTracking()
            .CountAsync(c => c.Status == CharacterStatus.Pending);

        int pendingReports = contentReports.Count(r => r.Status == ContentReportStatus.Pending);
        int processingReports = contentReports.Count(r => r.Status == ContentReportStatus.Processing);
        int resolvedReports = contentReports.Count(r => r.Status == ContentReportStatus.Resolve);
        int dismissedReports = contentReports.Count(r => r.Status == ContentReportStatus.Dismissed);

        var reportsByStatus = Enum.GetValues<ContentReportStatus>()
            .Select(st => new ReportStatusBreakdownDto
            {
                Status = st.ToString(),
                Count = contentReports.Count(r => r.Status == st)
            })
            .ToList();

        var reportsByTarget = Enum.GetValues<ReportTargetType>()
            .Select(tt => new ReportTargetBreakdownDto
            {
                TargetType = tt.ToString(),
                Count = contentReports.Count(r => r.TargetType == tt)
            })
            .ToList();

        return new DashboardModerationDto
        {
            TotalContentReports = contentReports.Count,
            PendingReportsCount = pendingReports,
            ProcessingReportsCount = processingReports,
            ResolvedReportsCount = resolvedReports,
            DismissedReportsCount = dismissedReports,
            TotalHandledReportsCount = resolvedReports + dismissedReports,
            TotalRestrictedKeywords = restrictedKeywords.Count,
            PendingRestrictedKeywordsCount = restrictedKeywords.Count(s => s == CommonStatus.Draft || s == CommonStatus.Pending),
            ActiveRestrictedKeywordsCount = restrictedKeywords.Count(s => s == CommonStatus.Active),
            TotalProhibitedThemes = prohibitedThemes.Count,
            PendingProhibitedThemesCount = prohibitedThemes.Count(s => s == CommonStatus.Draft || s == CommonStatus.Pending),
            ActiveProhibitedThemesCount = prohibitedThemes.Count(s => s == CommonStatus.Active),
            TotalPendingCharactersApprovalCount = pendingCharactersApproval,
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
