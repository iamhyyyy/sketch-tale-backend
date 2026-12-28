using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IStoryRoleCustomRepository : IGenericRepository<StoryRoleCustom>
{
    Task<IEnumerable<StoryRoleCustom>> GetRolesByStoryIdAsync(Guid storyCustomId);
    Task<IEnumerable<StoryRoleCustom>> GetAllRolesByStoryIdAsync(Guid storyCustomId);
}
