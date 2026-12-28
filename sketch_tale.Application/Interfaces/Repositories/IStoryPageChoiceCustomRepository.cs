using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IStoryPageChoiceCustomRepository : IGenericRepository<StoryPageChoiceCustom>
{
    Task<IEnumerable<StoryPageChoiceCustom>> GetChoicesByPageIdAsync(Guid pageId);
    Task<IEnumerable<StoryPageChoiceCustom>> GetChoicesByStoryIdAsync(Guid storyCustomId);
}
