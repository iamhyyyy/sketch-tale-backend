using Microsoft.AspNetCore.Http;
using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface IStoryQuizCustomService
{
    Task<IEnumerable<StoryQuizCustomDto>> GetQuizzesByStoryAsync(Guid storyCustomId);
    Task<IEnumerable<StoryQuizCustomDto>> GetQuizzesByPageAsync(Guid pageId);
    Task<StoryQuizCustomDto?> GetByIdAsync(Guid id);
    Task<StoryQuizCustomDto> CreateAsync(Guid pageId, CreateStoryQuizCustomDto dto, IFormFile? audioFile, IFormFile? picFile);
    Task<bool> UpdateAsync(Guid id, UpdateStoryQuizCustomDto dto, IFormFile? audioFile, IFormFile? picFile);
    Task<bool> DeleteAsync(Guid id);
}
