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

public class CharacterSlotCustomRepository : GenericRepository<CharacterSlotCustom>, ICharacterSlotCustomRepository
{
    public CharacterSlotCustomRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<CharacterSlotCustom>> GetSlotsByPageIdAsync(Guid pageId)
    {
        return await _dbSet
            .Where(s => s.StoryPageCustomId == pageId && s.Status == CommonStatus.Active)
            .ToListAsync();
    }
}
