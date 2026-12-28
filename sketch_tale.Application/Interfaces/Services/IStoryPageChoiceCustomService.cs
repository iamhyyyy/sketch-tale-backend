using Microsoft.AspNetCore.Http;
using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface IStoryPageChoiceCustomService
{
    Task<IEnumerable<StoryPageChoiceCustomDto>> GetChoicesByPageAsync(Guid pageId);
    Task<StoryPageChoiceCustomDto?> GetChoiceByIdAsync(Guid id);
    Task<StoryPageChoiceCustomDto> CreateChoiceAsync(Guid pageId, CreateStoryPageChoiceCustomDto dto, IFormFile? audioFile, IFormFile? iconFile);
    Task<bool> UpdateChoiceAsync(Guid id, UpdateStoryPageChoiceCustomDto dto, IFormFile? audioFile, IFormFile? iconFile);
    Task<bool> DeleteChoiceAsync(Guid id);
}
