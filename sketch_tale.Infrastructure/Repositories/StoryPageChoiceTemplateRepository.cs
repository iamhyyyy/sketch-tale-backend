using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using sketch_tale.Infrastructure.Data;

namespace sketch_tale.Infrastructure.Repositories;

public class StoryPageChoiceTemplateRepository : GenericRepository<StoryPageChoiceTemplate>, IStoryPageChoiceTemplateRepository
{
    public StoryPageChoiceTemplateRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<StoryPageChoiceTemplate>> GetBySourcePageIdAsync(Guid sourcePageId)
    {
        return await _dbSet
            .Include(c => c.TargetPage)
            .Where(c => c.SourcePageId == sourcePageId
                        && (c.TargetPage == null || c.TargetPage.Status != CommonStatus.Inactive))
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();
    }

    public async Task<IEnumerable<StoryPageChoiceTemplate>> GetByStoryIdAsync(Guid storyId)
    {
        return await _dbSet
            .Include(c => c.SourcePage)
            .Include(c => c.TargetPage)
            .Where(c => c.SourcePage.StoryTemplateId == storyId
                        && c.SourcePage.Status != CommonStatus.Inactive
                        && c.TargetPage.Status != CommonStatus.Inactive)
            .OrderBy(c => c.SourcePage.PageNumber)
            .ThenBy(c => c.DisplayOrder)
            .ToListAsync();
    }

    public async Task<StoryPageChoiceTemplate?> GetByIdWithPagesAsync(Guid id)
    {
        return await _dbSet
            .Include(c => c.SourcePage)
            .Include(c => c.TargetPage)
            .FirstOrDefaultAsync(c => c.Id == id);
    }
}
