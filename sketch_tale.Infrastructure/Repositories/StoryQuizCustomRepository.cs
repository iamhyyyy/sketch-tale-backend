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

public class StoryQuizCustomRepository : GenericRepository<StoryQuizCustom>, IStoryQuizCustomRepository
{
    public StoryQuizCustomRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<StoryQuizCustom>> GetQuizzesByPageIdAsync(Guid pageId)
    {
        return await _dbSet
            .Where(q => q.StoryPageCustomId == pageId && q.Status == CommonStatus.Active)
            .ToListAsync();
    }

    public async Task<IEnumerable<StoryQuizCustom>> GetQuizzesByStoryIdAsync(Guid storyCustomId)
    {
        return await _dbSet
            .Include(q => q.StoryPageCustom)
            .Where(q => q.StoryPageCustom.StoryCustomId == storyCustomId &&
                        q.StoryPageCustom.Status != CommonStatus.Inactive &&
                        q.Status == CommonStatus.Active)
            .ToListAsync();
    }

    public async Task<IEnumerable<StoryQuizCustom>> GetAllQuizzesByStoryIdAsync(Guid storyCustomId)
    {
        return await _dbSet
            .Include(q => q.StoryPageCustom)
            .Where(q => q.StoryPageCustom.StoryCustomId == storyCustomId)
            .ToListAsync();
    }
}
