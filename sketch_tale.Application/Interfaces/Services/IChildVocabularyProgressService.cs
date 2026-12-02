using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface IChildVocabularyProgressService
{
    /// <summary>
    /// Ghi nhận bé nhấn nghe phát âm từ vựng (tự động tạo mới hoặc tăng TotalListenCount và đánh dấu IsLearned = true).
    /// </summary>
    Task<ChildVocabularyProgressDto> RecordListenAsync(RecordVocabularyListenDto dto);

    /// <summary>
    /// Đánh dấu một từ vựng đã học (IsLearned = true) hoặc chưa học (IsLearned = false).
    /// </summary>
    Task<ChildVocabularyProgressDto> MarkLearnedAsync(MarkVocabularyLearnedDto dto);

    /// <summary>
    /// Lấy chi tiết tiến độ 1 từ vựng cụ thể của bé.
    /// </summary>
    Task<ChildVocabularyProgressDto> GetProgressByVocabularyAsync(Guid childProfileId, Guid vocabularyTemplateId);

    /// <summary>
    /// Lấy tổng quan và danh sách toàn bộ tiến độ học từ vựng của một bé.
    /// </summary>
    Task<ChildVocabularySummaryDto> GetProgressByChildIdAsync(Guid childProfileId);

    /// <summary>
    /// Lấy danh sách tất cả từ vựng của một cuốn truyện (StoryTemplate) kèm trạng thái đã học hay chưa của bé.
    /// </summary>
    Task<IEnumerable<ChildVocabularyProgressDto>> GetProgressByChildAndStoryAsync(Guid childProfileId, Guid storyTemplateId);

    /// <summary>
    /// Lấy danh sách tất cả từ vựng trên một trang truyện (StoryPageTemplate) kèm trạng thái đã học hay chưa của bé.
    /// </summary>
    Task<IEnumerable<ChildVocabularyProgressDto>> GetProgressByChildAndPageAsync(Guid childProfileId, Guid storyPageTemplateId);

    /// <summary>
    /// Đặt lại (reset) tiến độ của 1 từ vựng về chưa học (IsLearned = false, TotalListenCount = 0).
    /// </summary>
    Task<ChildVocabularyProgressDto> ResetVocabularyProgressAsync(Guid progressId);
}
