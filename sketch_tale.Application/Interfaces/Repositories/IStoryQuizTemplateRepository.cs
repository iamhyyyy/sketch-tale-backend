using sketch_tale.Domain.Entities;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IStoryQuizTemplateRepository : IGenericRepository<StoryQuizTemplate>
{
    // Quiz Active của tất cả các trang (chưa bị xoá) trong 1 truyện
    Task<IEnumerable<StoryQuizTemplate>> GetQuizzesByStoryIdAsync(Guid storyId);
    // Quiz mọi status của tất cả các trang trong 1 truyện (dùng cho CM và Publish/Unpublish)
    Task<IEnumerable<StoryQuizTemplate>> GetAllQuizzesByStoryIdAsync(Guid storyId);
    // Quiz Active của 1 trang
    Task<IEnumerable<StoryQuizTemplate>> GetQuizzesByPageIdAsync(Guid pageId);
}
