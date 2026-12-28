using Microsoft.AspNetCore.Http;
using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface IVocabularyCustomService
{
    Task<IEnumerable<VocabularyCustomDto>> GetVocabsByPageAsync(Guid pageId);
    Task<VocabularyCustomDto?> GetByIdAsync(Guid id);
    Task<VocabularyCustomDto> CreateAsync(Guid pageId, CreateVocabularyCustomDto dto, IFormFile? audioViFile, IFormFile? audioEnFile);
    Task<bool> UpdateAsync(Guid id, UpdateVocabularyCustomDto dto, IFormFile? audioViFile, IFormFile? audioEnFile);
    Task<bool> DeleteAsync(Guid id);
}
