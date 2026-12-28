using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories;

public interface IVocabularyCustomRepository : IGenericRepository<VocabularyCustom>
{
    Task<IEnumerable<VocabularyCustom>> GetVocabsByPageIdAsync(Guid pageId);
    Task<IEnumerable<VocabularyCustom>> GetVocabsByStoryIdAsync(Guid storyCustomId);
}
