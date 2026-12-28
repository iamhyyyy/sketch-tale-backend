using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using sketch_tale.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Infrastructure.Repositories;

public class StoryCustomRepository : GenericRepository<StoryCustom>, IStoryCustomRepository
{
    public StoryCustomRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<StoryCustom>> GetByParentUserIdAsync(Guid parentUserId)
    {
        return await _dbSet
            .Where(s => s.CreateBy == parentUserId && s.Status != CommonStatus.Inactive)
            .OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<StoryCustom>> GetActiveByParentUserIdAsync(Guid parentUserId)
    {
        return await _dbSet
            .Where(s => s.CreateBy == parentUserId && s.Status == CommonStatus.Active)
            .OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt)
            .ToListAsync();
    }
}
