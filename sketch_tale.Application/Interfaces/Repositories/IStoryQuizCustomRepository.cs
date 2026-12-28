using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IStoryQuizCustomRepository : IGenericRepository<StoryQuizCustom>
{
    Task<IEnumerable<StoryQuizCustom>> GetQuizzesByPageIdAsync(Guid pageId);
    Task<IEnumerable<StoryQuizCustom>> GetQuizzesByStoryIdAsync(Guid storyCustomId);
    Task<IEnumerable<StoryQuizCustom>> GetAllQuizzesByStoryIdAsync(Guid storyCustomId);
}
