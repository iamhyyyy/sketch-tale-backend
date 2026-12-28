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

public class StoryRoleCustomRepository : GenericRepository<StoryRoleCustom>, IStoryRoleCustomRepository
{
    public StoryRoleCustomRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<StoryRoleCustom>> GetRolesByStoryIdAsync(Guid storyCustomId)
    {
        return await _dbSet
            .Where(r => r.StoryCustomId == storyCustomId && r.Status == CommonStatus.Active)
            .OrderBy(r => r.StoryRoleType)
            .ToListAsync();
    }

    public async Task<IEnumerable<StoryRoleCustom>> GetAllRolesByStoryIdAsync(Guid storyCustomId)
    {
        return await _dbSet
            .Where(r => r.StoryCustomId == storyCustomId)
            .OrderBy(r => r.StoryRoleType)
            .ToListAsync();
    }
}
