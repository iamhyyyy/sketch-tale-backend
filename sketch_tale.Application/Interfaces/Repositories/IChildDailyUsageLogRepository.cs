using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IChildDailyUsageLogRepository : IGenericRepository<ChildDailyUsageLog>
{
    Task<ChildDailyUsageLog?> GetByChildAndDateAsync(Guid childProfileId, DateOnly logDate);
    Task<IEnumerable<ChildDailyUsageLog>> GetByChildProfileIdAsync(Guid childProfileId, DateOnly? fromDate = null, DateOnly? toDate = null);
}
