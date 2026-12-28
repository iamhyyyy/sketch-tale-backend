using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface ICharacterSlotCustomRepository : IGenericRepository<CharacterSlotCustom>
{
    Task<IEnumerable<CharacterSlotCustom>> GetSlotsByPageIdAsync(Guid pageId);
}
