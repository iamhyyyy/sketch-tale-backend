using sketch_tale.Domain.Entities;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IStoryPageChoiceTemplateRepository : IGenericRepository<StoryPageChoiceTemplate>
{
    Task<IEnumerable<StoryPageChoiceTemplate>> GetBySourcePageIdAsync(Guid sourcePageId);
    Task<IEnumerable<StoryPageChoiceTemplate>> GetByStoryIdAsync(Guid storyId);
    Task<StoryPageChoiceTemplate?> GetByIdWithPagesAsync(Guid id);
}
