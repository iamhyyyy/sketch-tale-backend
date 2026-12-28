using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface ICharacterSlotCustomService
{
    Task<IEnumerable<CharacterSlotCustomDto>> GetSlotsByPageAsync(Guid pageId);
    Task<CharacterSlotCustomDto> CreateSlotAsync(Guid pageId, CreateCharacterSlotCustomDto dto);
    Task<bool> UpdateSlotAsync(Guid id, UpdateCharacterSlotCustomDto dto);
    Task<bool> DeleteSlotAsync(Guid id);
}
