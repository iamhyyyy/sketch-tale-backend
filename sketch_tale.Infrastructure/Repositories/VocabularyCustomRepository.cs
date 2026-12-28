using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;
using sketch_tale.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Infrastructure.Repositories;

public class VocabularyCustomRepository : GenericRepository<VocabularyCustom>, IVocabularyCustomRepository
{
    public VocabularyCustomRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<VocabularyCustom>> GetVocabsByPageIdAsync(Guid pageId)
    {
        return await _dbSet
            .Where(v => v.StoryPageCustomId == pageId)
            .ToListAsync();
    }

    public async Task<IEnumerable<VocabularyCustom>> GetVocabsByStoryIdAsync(Guid storyCustomId)
    {
        var pageIds = await _context.StoryPageCustoms
            .Where(p => p.StoryCustomId == storyCustomId)
            .Select(p => p.Id)
            .ToListAsync();

        return await _dbSet
            .Where(v => pageIds.Contains(v.StoryPageCustomId))
            .ToListAsync();
    }
}
