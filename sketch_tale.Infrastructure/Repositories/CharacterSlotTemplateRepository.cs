using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using sketch_tale.Infrastructure.Data;

namespace sketch_tale.Infrastructure.Repositories;

public class CharacterSlotTemplateRepository : GenericRepository<CharacterSlotTemplate>, ICharacterSlotTemplateRepository
{
    public CharacterSlotTemplateRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<CharacterSlotTemplate>> GetSlotsByPageIdAsync(Guid pageId)
    {
        return await _dbSet
            .Where(s => s.StoryPageTemplateId == pageId
                        && s.Status != CommonStatus.Inactive
                        && s.StoryRoleTemplate.Status != CommonStatus.Inactive)
            .ToListAsync();
    }

    public async Task<bool> HasSlotsByRoleIdAsync(Guid roleId)
    {
        return await _dbSet
            .AnyAsync(s => s.StoryRoleTemplateId == roleId
                           && s.Status != CommonStatus.Inactive
                           && s.StoryPageTemplate.Status != CommonStatus.Inactive);
    }
}
