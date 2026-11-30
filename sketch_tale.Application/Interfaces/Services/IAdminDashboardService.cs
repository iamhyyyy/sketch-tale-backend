using sketch_tale.Application.DTOs;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface IAdminDashboardService
{
    Task<DashboardOverviewDto> GetOverviewAsync(DashboardFilterDto filter);
    Task<DashboardRevenueDto> GetRevenueAsync(DashboardFilterDto filter);
    Task<DashboardSubscriptionsDto> GetSubscriptionsAsync(DashboardFilterDto filter);
    Task<DashboardUsersDto> GetUsersAsync(DashboardFilterDto filter);
    Task<DashboardStoriesDto> GetStoriesAsync(int topLimit = 10);
    Task<DashboardReadingDto> GetReadingAsync(DashboardFilterDto filter);
    Task<DashboardAiCreditsDto> GetAiCreditsAsync(DashboardFilterDto filter);
    Task<DashboardModerationDto> GetModerationAsync();
}
