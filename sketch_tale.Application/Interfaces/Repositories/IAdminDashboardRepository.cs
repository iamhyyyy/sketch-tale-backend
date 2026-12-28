using sketch_tale.Application.DTOs;
using System;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IAdminDashboardRepository
{
    Task<DashboardOverviewData> GetOverviewDataAsync(Guid freePlanId);
    Task<DashboardRevenueData> GetRevenueDataAsync();
    Task<DashboardSubscriptionsData> GetSubscriptionsDataAsync();
    Task<DashboardUsersData> GetUsersDataAsync(DateTime from, DateTime to);
    Task<DashboardStoriesData> GetStoriesDataAsync();
    Task<DashboardReadingData> GetReadingDataAsync(DateTime from, DateTime to);
    Task<DashboardAiCreditsData> GetAiCreditsDataAsync(DateTime from, DateTime to);
    Task<DashboardModerationData> GetModerationDataAsync();
}
