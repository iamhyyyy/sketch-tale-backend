using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface IStoryRoleCustomService
{
    Task<IEnumerable<StoryRoleCustomDto>> GetRolesByStoryAsync(Guid storyCustomId);
    Task<StoryRoleCustomDto?> GetByIdAsync(Guid id);
    Task<StoryRoleCustomDto> CreateRoleAsync(Guid storyCustomId, CreateStoryRoleCustomDto dto);
    Task<bool> UpdateRoleAsync(Guid id, UpdateStoryRoleCustomDto dto);
    Task<bool> DeleteRoleAsync(Guid id);
}
