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

public class StoryPageCustomRepository : GenericRepository<StoryPageCustom>, IStoryPageCustomRepository
{
    public StoryPageCustomRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<StoryPageCustom>> GetPagesByStoryIdAsync(Guid storyCustomId)
    {
        return await _dbSet
            .Where(p => p.StoryCustomId == storyCustomId && p.Status == CommonStatus.Active)
            .OrderBy(p => p.PageNumber)
            .ToListAsync();
    }

    public async Task<IEnumerable<StoryPageCustom>> GetAllPagesByStoryIdAsync(Guid storyCustomId)
    {
        return await _dbSet
            .Where(p => p.StoryCustomId == storyCustomId)
            .OrderBy(p => p.PageNumber)
            .ToListAsync();
    }

    public async Task<StoryPageCustom?> GetByIdWithChoicesAsync(Guid pageId)
    {
        return await _dbSet
            .Include(p => p.OutgoingChoices.OrderBy(c => c.DisplayOrder))
                .ThenInclude(c => c.TargetPage)
            .FirstOrDefaultAsync(p => p.Id == pageId);
    }
}
