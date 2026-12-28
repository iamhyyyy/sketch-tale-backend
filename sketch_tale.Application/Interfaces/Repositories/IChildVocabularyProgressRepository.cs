using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IChildVocabularyProgressRepository : IGenericRepository<ChildVocabularyProgress>
{
    Task<ChildVocabularyProgress?> GetByChildAndVocabularyAsync(Guid childProfileId, Guid vocabularyTemplateId);
    Task<ChildVocabularyProgress?> GetByChildAndCustomVocabularyAsync(Guid childProfileId, Guid vocabularyCustomId);
    Task<IEnumerable<ChildVocabularyProgress>> GetByChildProfileIdAsync(Guid childProfileId);
    Task<IEnumerable<ChildVocabularyProgress>> GetByChildAndStoryTemplateAsync(Guid childProfileId, Guid storyTemplateId);
    Task<IEnumerable<ChildVocabularyProgress>> GetByChildAndPageAsync(Guid childProfileId, Guid storyPageTemplateId);
    Task<bool> StoryTemplateExistsAsync(Guid storyTemplateId);
    Task<string?> GetStoryTitleByIdAsync(Guid storyTemplateId);
}
