using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Enums;
using sketch_tale.Infrastructure.Data;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Infrastructure.Repositories;

public class AdminDashboardRepository : IAdminDashboardRepository
{
    private readonly AppDbContext _context;

    public AdminDashboardRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardOverviewData> GetOverviewDataAsync(Guid freePlanId)
    {
        var successPayments = await _context.PaymentTransactions
            .AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Success)
            .Select(p => new DashboardPaymentRecord(
                p.Amount,
                p.PayDate ?? p.CreatedAt,
                p.ParentProfileId,
                Guid.Empty))
            .ToListAsync();

        var parents = await _context.ParentProfiles
            .AsNoTracking()
            .Select(p => new DashboardParentRecord(p.Id, p.CreatedAt, p.SubscriptionPlanId))
            .ToListAsync();

        var children = await _context.ChildProfiles
            .AsNoTracking()
            .Select(c => new DashboardChildRecord(c.Id, c.CreatedAt))
            .ToListAsync();

        var paidSubscriptions = await _context.Subscriptions
            .AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.SubscriptionPlanId != freePlanId && s.Plan.Price > 0 &&
                        (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Expired))
            .Select(s => new DashboardSubscriptionRecord(
                s.Id,
                s.ParentProfileId,
                s.SubscriptionPlanId,
                s.StartDate,
                s.Status))
            .ToListAsync();

        var storyTemplateDates = await _context.StoryTemplates
            .AsNoTracking()
            .Select(s => s.CreatedAt)
            .ToListAsync();

        var generatedStoryDates = await _context.GeneratedStories
            .AsNoTracking()
            .Select(g => g.CreatedAt)
            .ToListAsync();

        var readingLogDates = await _context.ReadingLogs
            .AsNoTracking()
            .Select(r => r.CreatedAt)
            .ToListAsync();

        var spentCredits = await _context.CreditTransactionLogs
            .AsNoTracking()
            .Where(c => c.ActionType == ActionType.Spend)
            .Select(c => new DashboardCreditLogRecord(c.ActionType, c.FeatureKey, c.Amount, c.CreatedAt))
            .ToListAsync();

        return new DashboardOverviewData
        {
            SuccessPayments = successPayments,
            Parents = parents,
            Children = children,
            PaidSubscriptions = paidSubscriptions,
            StoryTemplateCreatedDates = storyTemplateDates,
            GeneratedStoryCreatedDates = generatedStoryDates,
            ReadingLogCreatedDates = readingLogDates,
            SpentCredits = spentCredits
        };
    }

    public async Task<DashboardRevenueData> GetRevenueDataAsync()
    {
        var plans = await _context.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(p => p.Price)
            .Select(p => new DashboardPlanRecord(p.Id, p.Code, p.Name, p.Price))
            .ToListAsync();

        var successPayments = await _context.PaymentTransactions
            .AsNoTracking()
            .Include(p => p.Subscription)
            .Where(p => p.Status == PaymentStatus.Success)
            .Select(p => new DashboardPaymentRecord(
                p.Amount,
                p.PayDate ?? p.CreatedAt,
                p.ParentProfileId,
                p.Subscription != null ? p.Subscription.SubscriptionPlanId : Guid.Empty))
            .ToListAsync();

        return new DashboardRevenueData
        {
            Plans = plans,
            SuccessPayments = successPayments
        };
    }

    public async Task<DashboardSubscriptionsData> GetSubscriptionsDataAsync()
    {
        var plans = await _context.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(p => p.Price)
            .Select(p => new DashboardPlanRecord(p.Id, p.Code, p.Name, p.Price))
            .ToListAsync();

        var parents = await _context.ParentProfiles
            .AsNoTracking()
            .Select(p => new DashboardParentRecord(p.Id, p.CreatedAt, p.SubscriptionPlanId))
            .ToListAsync();

        var subscriptions = await _context.Subscriptions
            .AsNoTracking()
            .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Expired)
            .OrderBy(s => s.StartDate)
            .Select(s => new DashboardSubscriptionRecord(
                s.Id,
                s.ParentProfileId,
                s.SubscriptionPlanId,
                s.StartDate,
                s.Status))
            .ToListAsync();

        return new DashboardSubscriptionsData
        {
            Plans = plans,
            Parents = parents,
            ActiveOrExpiredSubscriptions = subscriptions
        };
    }

    public async Task<DashboardUsersData> GetUsersDataAsync(DateTime from, DateTime to)
    {
        var users = await _context.Users
            .AsNoTracking()
            .Select(u => new DashboardUserRecord(u.Id, u.CreatedAt, u.LastLoginAt))
            .ToListAsync();

        var roles = await _context.Roles
            .AsNoTracking()
            .Select(r => new DashboardRoleRecord(r.Id, r.Name ?? string.Empty))
            .ToListAsync();

        var userRoles = await _context.UserRoles
            .AsNoTracking()
            .Select(ur => new DashboardUserRoleRecord(ur.UserId, ur.RoleId))
            .ToListAsync();

        var parents = await _context.ParentProfiles
            .AsNoTracking()
            .Select(p => new DashboardParentRecord(p.Id, p.CreatedAt, p.SubscriptionPlanId))
            .ToListAsync();

        var children = await _context.ChildProfiles
            .AsNoTracking()
            .Select(c => new DashboardChildRecord(c.Id, c.CreatedAt))
            .ToListAsync();

        var fromDateOnly = DateOnly.FromDateTime(from);
        var toDateOnly = DateOnly.FromDateTime(to);

        var dailyUsageLogs = await _context.ChildDailyUsageLogs
            .AsNoTracking()
            .Where(d => d.LogDate >= fromDateOnly && d.LogDate <= toDateOnly)
            .Select(d => new DashboardDailyUsageRecord(d.ChildProfileId, d.LogDate))
            .ToListAsync();

        var readingLogs = await _context.ReadingLogs
            .AsNoTracking()
            .Where(r => r.CreatedAt >= from && r.CreatedAt <= to)
            .Select(r => new DashboardReadingLogRecord(
                r.Id,
                r.ChildProfileId,
                r.GeneratedStoryId,
                r.IsCompleted,
                r.ReadDurationSeconds,
                r.CreatedAt))
            .ToListAsync();

        return new DashboardUsersData
        {
            Users = users,
            Roles = roles,
            UserRoles = userRoles,
            Parents = parents,
            Children = children,
            DailyUsageLogs = dailyUsageLogs,
            ReadingLogs = readingLogs
        };
    }

    public async Task<DashboardStoriesData> GetStoriesDataAsync()
    {
        var themes = await _context.EducationThemes
            .AsNoTracking()
            .OrderBy(t => t.NameVi)
            .Select(t => new DashboardThemeRecord(t.Id, t.NameVi, t.NameEn))
            .ToListAsync();

        // Project các cột cần thiết của StoryTemplates để tránh phụ thuộc vào shadow foreign key
        var storyTemplates = await _context.StoryTemplates
            .AsNoTracking()
            .Select(s => new DashboardStoryTemplateRecord(
                s.Id,
                s.EducationThemeId,
                s.Title,
                s.CoverImageUrl,
                s.Status))
            .ToListAsync();

        var generatedStories = await _context.GeneratedStories
            .AsNoTracking()
            .Select(g => new DashboardGeneratedStoryRecord(
                g.Id,
                g.ChildProfileId,
                g.StoryId,
                g.Status))
            .ToListAsync();

        var readingLogs = await _context.ReadingLogs
            .AsNoTracking()
            .Select(r => new DashboardReadingLogRecord(
                r.Id,
                r.ChildProfileId,
                r.GeneratedStoryId,
                r.IsCompleted,
                r.ReadDurationSeconds,
                r.CreatedAt))
            .ToListAsync();

        return new DashboardStoriesData
        {
            Themes = themes,
            StoryTemplates = storyTemplates,
            GeneratedStories = generatedStories,
            ReadingLogs = readingLogs
        };
    }

    public async Task<DashboardReadingData> GetReadingDataAsync(DateTime from, DateTime to)
    {
        var readingLogs = await _context.ReadingLogs
            .AsNoTracking()
            .Where(r => r.CreatedAt >= from && r.CreatedAt <= to)
            .Select(r => new DashboardReadingLogRecord(
                r.Id,
                r.ChildProfileId,
                r.GeneratedStoryId,
                r.IsCompleted,
                r.ReadDurationSeconds,
                r.CreatedAt))
            .ToListAsync();

        var quizAnswers = await _context.ChildQuizAnswers
            .AsNoTracking()
            .Where(q => q.CreatedAt >= from && q.CreatedAt <= to)
            .Select(q => new DashboardQuizAnswerRecord(q.Id, q.ReadingLogId, q.IsCorrect, q.CreatedAt))
            .ToListAsync();

        return new DashboardReadingData
        {
            ReadingLogs = readingLogs,
            QuizAnswers = quizAnswers
        };
    }

    public async Task<DashboardAiCreditsData> GetAiCreditsDataAsync(DateTime from, DateTime to)
    {
        var aiGenerations = await _context.AICharacterGenerates
            .AsNoTracking()
            .Where(a => a.CreatedAt >= from && a.CreatedAt <= to)
            .Select(a => new DashboardAiGenerationRecord(a.Id, a.AIGenStatus, a.CreatedAt))
            .ToListAsync();

        var aiUsageLogs = await _context.AIUsageLogs
            .AsNoTracking()
            .Where(a => a.CreatedAt >= from && a.CreatedAt <= to)
            .Select(a => new DashboardAiUsageRecord(a.ActionType, a.TokenUsed, a.CostAmount, a.CreatedAt))
            .ToListAsync();

        var creditLogs = await _context.CreditTransactionLogs
            .AsNoTracking()
            .Where(c => c.CreatedAt >= from && c.CreatedAt <= to)
            .Select(c => new DashboardCreditLogRecord(c.ActionType, c.FeatureKey, c.Amount, c.CreatedAt))
            .ToListAsync();

        var creditCosts = await _context.CreditCosts
            .AsNoTracking()
            .Select(c => new DashboardCreditCostRecord(c.FeatureKey, c.FeatureNameVi))
            .ToListAsync();

        return new DashboardAiCreditsData
        {
            AiGenerations = aiGenerations,
            AiUsageLogs = aiUsageLogs,
            CreditLogs = creditLogs,
            CreditCosts = creditCosts
        };
    }

    public async Task<DashboardModerationData> GetModerationDataAsync()
    {
        var contentReports = await _context.ContentReports
            .AsNoTracking()
            .Select(r => new DashboardContentReportRecord(r.Status, r.TargetType))
            .ToListAsync();

        var restrictedKeywords = await _context.RestrictedKeywords
            .AsNoTracking()
            .Select(k => k.Status)
            .ToListAsync();

        var prohibitedThemes = await _context.ProhibitedThemes
            .AsNoTracking()
            .Select(t => t.Status)
            .ToListAsync();

        var pendingCharactersApproval = await _context.Characters
            .AsNoTracking()
            .CountAsync(c => c.Status == CharacterStatus.Pending);

        return new DashboardModerationData
        {
            ContentReports = contentReports,
            RestrictedKeywordStatuses = restrictedKeywords,
            ProhibitedThemeStatuses = prohibitedThemes,
            PendingCharactersApprovalCount = pendingCharactersApproval
        };
    }
}
