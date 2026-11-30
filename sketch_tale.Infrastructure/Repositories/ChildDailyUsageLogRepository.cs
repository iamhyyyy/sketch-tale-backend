using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;
using sketch_tale.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Infrastructure.Repositories;

public class ChildDailyUsageLogRepository : GenericRepository<ChildDailyUsageLog>, IChildDailyUsageLogRepository
{
    public ChildDailyUsageLogRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<ChildDailyUsageLog?> GetByChildAndDateAsync(Guid childProfileId, DateOnly logDate)
    {
        return await _dbSet
            .FirstOrDefaultAsync(d => d.ChildProfileId == childProfileId && d.LogDate == logDate);
    }

    public async Task<IEnumerable<ChildDailyUsageLog>> GetByChildProfileIdAsync(
        Guid childProfileId,
        DateOnly? fromDate = null,
        DateOnly? toDate = null)
    {
        var query = _dbSet.Where(d => d.ChildProfileId == childProfileId);

        if (fromDate.HasValue)
        {
            query = query.Where(d => d.LogDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(d => d.LogDate <= toDate.Value);
        }

        return await query
            .OrderByDescending(d => d.LogDate)
            .ToListAsync();
    }
}
