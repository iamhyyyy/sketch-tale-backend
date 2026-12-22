using sketch_tale.Domain.Entities;

namespace sketch_tale.Application.Interfaces.Repositories
{
    public interface IStoryPageTemplateRepository : IGenericRepository<StoryPageTemplate>
    {
        Task<IEnumerable<StoryPageTemplate>> GetPagesByStoryIdAsync(Guid storyId);
        Task<IEnumerable<StoryPageTemplate>> GetAllPagesByStoryIdAsync(Guid storyId);
        Task<StoryPageTemplate?> GetByIdWithChoicesAsync(Guid pageId);
        Task<bool> HasChoicesAsync(Guid pageId);
        Task<bool> HasOutgoingChoicesAsync(Guid pageId);
    }
}
