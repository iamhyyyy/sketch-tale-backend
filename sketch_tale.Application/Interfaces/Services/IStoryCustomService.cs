using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface IStoryCustomService
{
    Task<IEnumerable<StoryCustomDto>> GetMyCustomStoriesAsync();
    Task<IEnumerable<StoryCustomDto>> GetPublishedCustomStoriesForChildAsync(Guid childProfileId);
    Task<StoryCustomDto?> GetByIdAsync(Guid id);
    Task<StoryCustomDto> CloneFromTemplateAsync(CloneStoryTemplateToCustomDto dto);
    Task<bool> UpdateAsync(Guid id, UpdateStoryCustomDto dto);
    Task<bool> DeleteAsync(Guid id);
    Task<StoryCustomDto> PublishAsync(Guid id, PublishStoryCustomDto dto);
    Task<bool> UnpublishAsync(Guid id);
}
