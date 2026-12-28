using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IStoryCustomRepository : IGenericRepository<StoryCustom>
{
    Task<IEnumerable<StoryCustom>> GetByParentUserIdAsync(Guid parentUserId);
    Task<IEnumerable<StoryCustom>> GetActiveByParentUserIdAsync(Guid parentUserId);
}
