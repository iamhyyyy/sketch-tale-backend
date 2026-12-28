using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IStoryPageCustomRepository : IGenericRepository<StoryPageCustom>
{
    Task<IEnumerable<StoryPageCustom>> GetPagesByStoryIdAsync(Guid storyCustomId);
    Task<IEnumerable<StoryPageCustom>> GetAllPagesByStoryIdAsync(Guid storyCustomId);
    Task<StoryPageCustom?> GetByIdWithChoicesAsync(Guid pageId);
}
