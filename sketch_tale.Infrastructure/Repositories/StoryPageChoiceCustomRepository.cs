using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;
using sketch_tale.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Infrastructure.Repositories;

public class StoryPageChoiceCustomRepository : GenericRepository<StoryPageChoiceCustom>, IStoryPageChoiceCustomRepository
{
    public StoryPageChoiceCustomRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<StoryPageChoiceCustom>> GetChoicesByPageIdAsync(Guid pageId)
    {
        return await _dbSet
            .Where(c => c.SourcePageId == pageId)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();
    }

    public async Task<IEnumerable<StoryPageChoiceCustom>> GetChoicesByStoryIdAsync(Guid storyCustomId)
    {
        return await _dbSet
            .Include(c => c.SourcePage)
            .Where(c => c.SourcePage.StoryCustomId == storyCustomId)
            .OrderBy(c => c.SourcePage.PageNumber)
            .ThenBy(c => c.DisplayOrder)
            .ToListAsync();
    }
}
