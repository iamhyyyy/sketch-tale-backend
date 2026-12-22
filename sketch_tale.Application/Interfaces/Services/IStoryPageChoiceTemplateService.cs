using Microsoft.AspNetCore.Http;
using sketch_tale.Application.DTOs;

namespace sketch_tale.Application.Interfaces.Services;

public interface IStoryPageChoiceTemplateService
{
    Task<IEnumerable<StoryPageChoiceTemplateDto>> GetChoicesByPageAsync(Guid pageId);
    Task<StoryPageChoiceTemplateDto?> GetChoiceByIdAsync(Guid choiceId);
    Task<StoryPageChoiceTemplateDto> CreateChoiceAsync(Guid sourcePageId, CreateStoryPageChoiceTemplateDto dto, IFormFile? audioFile = null, IFormFile? iconFile = null);
    Task<bool> UpdateChoiceAsync(Guid choiceId, UpdateStoryPageChoiceTemplateDto dto, IFormFile? audioFile = null, IFormFile? iconFile = null);
    Task<bool> DeleteChoiceAsync(Guid choiceId);
    Task<StoryGraphDto> GetStoryGraphAsync(Guid storyId);
}
