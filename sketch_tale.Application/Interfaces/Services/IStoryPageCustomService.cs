using Microsoft.AspNetCore.Http;
using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface IStoryPageCustomService
{
    Task<IEnumerable<StoryPageCustomDto>> GetPagesByStoryAsync(Guid storyCustomId);
    Task<StoryPageCustomDto?> GetPageByIdAsync(Guid id);
    Task<StoryPageCustomDto> CreatePageAsync(Guid storyCustomId, CreateStoryPageCustomDto dto, IFormFile? backgroundFile, IFormFile? audioFile, IFormFile? choicePromptAudioFile);
    Task<bool> UpdatePageAsync(Guid id, UpdateStoryPageCustomDto dto, IFormFile? backgroundFile, IFormFile? audioFile, IFormFile? choicePromptAudioFile);
    Task<bool> DeletePageAsync(Guid id);
    Task<bool> ReorderPagesAsync(Guid storyCustomId, ReorderCustomPagesDto dto);
}
