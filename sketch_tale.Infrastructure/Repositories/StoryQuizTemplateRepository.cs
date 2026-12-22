using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using sketch_tale.Infrastructure.Data;

namespace sketch_tale.Infrastructure.Repositories;

public class StoryQuizTemplateRepository : GenericRepository<StoryQuizTemplate>, IStoryQuizTemplateRepository
{
    public StoryQuizTemplateRepository(AppDbContext context) : base(context)
    {
    }

    // Quiz giờ gắn theo trang => lọc theo truyện phải đi qua StoryPageTemplate.StoryTemplateId
    public async Task<IEnumerable<StoryQuizTemplate>> GetQuizzesByStoryIdAsync(Guid storyId)
    {
        return await _dbSet
            .Where(q => q.StoryPageTemplate.StoryTemplateId == storyId
                        && q.Status != CommonStatus.Inactive
                        && q.StoryPageTemplate.Status != CommonStatus.Inactive)
            .OrderBy(q => q.StoryPageTemplate.PageNumber)
            .ThenBy(q => q.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<StoryQuizTemplate>> GetAllQuizzesByStoryIdAsync(Guid storyId)
    {
        return await _dbSet
            .Where(q => q.StoryPageTemplate.StoryTemplateId == storyId)
            .OrderBy(q => q.StoryPageTemplate.PageNumber)
            .ThenBy(q => q.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<StoryQuizTemplate>> GetQuizzesByPageIdAsync(Guid pageId)
    {
        return await _dbSet
            .Where(q => q.StoryPageTemplateId == pageId && q.Status != CommonStatus.Inactive)
            .OrderBy(q => q.CreatedAt)
            .ToListAsync();
    }
}
