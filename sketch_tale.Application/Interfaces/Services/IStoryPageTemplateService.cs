using Microsoft.AspNetCore.Http;
using sketch_tale.Application.DTOs;

namespace sketch_tale.Application.Interfaces.Services;

public interface IStoryPageTemplateService
{
    //Story Page
    Task<IEnumerable<StoryPageTemplateDto>> GetPagesByStoryAsync(Guid storyId);
    Task<IEnumerable<StoryPageTemplateDto>> GetAllPagesByStoryAsync(Guid storyId);
    Task<StoryPageTemplateDto> GetPageByIdAsync(Guid pageId);
    Task<StoryPageTemplateDto> CreatePageAsync(Guid storyId, CreateStoryPageTemplateDto dto, IFormFile? imageFile = null, IFormFile? audioFile = null, IFormFile? choicePromptAudioFile = null);
    Task<bool> UpdatePageAsync(Guid pageId, UpdateStoryPageTemplateDto dto, IFormFile? imageFile = null, IFormFile? audioFile = null, IFormFile? choicePromptAudioFile = null);
    Task<bool> DeletePageAsync(Guid pageId);
    Task<bool> ReorderPagesAsync(Guid storyId, ReorderStoryPagesDto dto);
}
