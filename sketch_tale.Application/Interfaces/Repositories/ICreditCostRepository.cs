using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;

namespace sketch_tale.Domain.Interfaces;

public interface ICreditCostRepository : IGenericRepository<CreditCost>
{
    Task<int> GetCostByFeatureKeyAsync(string featureKey, int defaultCost);
    Task<int> GetCostByFeatureKey(string featureKey);
}