using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;
using sketch_tale.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Infrastructure.Repositories;

public class ChildVocabularyProgressRepository : GenericRepository<ChildVocabularyProgress>, IChildVocabularyProgressRepository
{
    public ChildVocabularyProgressRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<ChildVocabularyProgress?> GetByChildAndVocabularyAsync(Guid childProfileId, Guid vocabularyTemplateId)
    {
        return await _dbSet
            .Include(p => p.VocabularyTemplate)
            .FirstOrDefaultAsync(p => p.ChildProfileId == childProfileId && p.VocabularyTemplateId == vocabularyTemplateId);
    }

    public async Task<ChildVocabularyProgress?> GetByChildAndCustomVocabularyAsync(Guid childProfileId, Guid vocabularyCustomId)
    {
        return await _dbSet
            .Include(p => p.VocabularyCustom)
            .FirstOrDefaultAsync(p => p.ChildProfileId == childProfileId && p.VocabularyCustomId == vocabularyCustomId);
    }

    public async Task<IEnumerable<ChildVocabularyProgress>> GetByChildProfileIdAsync(Guid childProfileId)
    {
        return await _dbSet
            .Include(p => p.VocabularyTemplate)
            .Include(p => p.VocabularyCustom)
            .Where(p => p.ChildProfileId == childProfileId)
            .OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<ChildVocabularyProgress>> GetByChildAndStoryTemplateAsync(Guid childProfileId, Guid storyTemplateId)
    {
        var pageIds = await _context.StoryPageTemplates
            .Where(page => page.StoryTemplateId == storyTemplateId)
            .Select(page => page.Id)
            .ToListAsync();

        return await _dbSet
            .Include(p => p.VocabularyTemplate)
            .Where(p => p.ChildProfileId == childProfileId &&
                        p.VocabularyTemplate != null &&
                        pageIds.Contains(p.VocabularyTemplate.StoryPageTemplateId))
            .OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<ChildVocabularyProgress>> GetByChildAndPageAsync(Guid childProfileId, Guid storyPageTemplateId)
    {
        return await _dbSet
            .Include(p => p.VocabularyTemplate)
            .Where(p => p.ChildProfileId == childProfileId &&
                        p.VocabularyTemplate != null &&
                        p.VocabularyTemplate.StoryPageTemplateId == storyPageTemplateId)
            .OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt)
            .ToListAsync();
    }

    public async Task<bool> StoryTemplateExistsAsync(Guid storyTemplateId)
    {
        return await _context.StoryTemplates
            .AnyAsync(s => s.Id == storyTemplateId);
    }

    public async Task<string?> GetStoryTitleByIdAsync(Guid storyTemplateId)
    {
        return await _context.StoryTemplates
            .Where(s => s.Id == storyTemplateId)
            .Select(s => s.Title)
            .FirstOrDefaultAsync();
    }
}
