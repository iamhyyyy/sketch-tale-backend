using System;
using System.Collections.Generic;

namespace sketch_tale.Application.DTOs;

/// <summary>
/// DTO dùng khi bé nhấn nghe phát âm từ vựng trong trang truyện hoặc thẻ từ.
/// </summary>
public class RecordVocabularyListenDto
{
    public Guid VocabularyTemplateId { get; set; }
    public Guid? VocabularyCustomId { get; set; }
    public Guid? ChildProfileId { get; set; }
    public int ListenIncrement { get; set; } = 1;
}

/// <summary>
/// DTO dùng để đánh dấu 1 từ vựng đã học hay chưa học (IsLearned = true/false).
/// </summary>
public class MarkVocabularyLearnedDto
{
    public Guid VocabularyTemplateId { get; set; }
    public Guid? VocabularyCustomId { get; set; }
    public Guid? ChildProfileId { get; set; }
    public bool IsLearned { get; set; } = true;
}

/// <summary>
/// DTO chi tiết tiến độ học 1 từ vựng của bé (kèm thông tin từ vựng và trang truyện).
/// </summary>
public class ChildVocabularyProgressDto : BaseFieldDto
{
    public Guid ChildProfileId { get; set; }
    public Guid VocabularyTemplateId { get; set; }
    public Guid StoryPageTemplateId { get; set; }
    public Guid? StoryTemplateId { get; set; }
    public string? StoryTitle { get; set; }
    public int? PageNumber { get; set; }

    // Thông tin từ vựng từ VocabularyTemplate
    public string WordVi { get; set; } = string.Empty;
    public string WordEn { get; set; } = string.Empty;
    public string Meaning { get; set; } = string.Empty;
    public string IPA { get; set; } = string.Empty;
    public string AudioUrlVi { get; set; } = string.Empty;
    public string AudioUrlEn { get; set; } = string.Empty;

    // Trạng thái học tập của bé trên từ vựng này
    public int TotalListenCount { get; set; }
    public bool IsLearned { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// DTO tổng quan tiến độ học từ vựng của một bé (hiển thị ở Góc của bé hoặc Dashboard phụ huynh).
/// </summary>
public class ChildVocabularySummaryDto
{
    public Guid ChildProfileId { get; set; }
    public string ChildNickName { get; set; } = string.Empty;

    public int TotalVocabulariesTracked { get; set; }
    public int TotalLearnedVocabularies { get; set; }
    public int TotalUnlearnedVocabularies { get; set; }
    public int TotalListenCount { get; set; }

    public List<ChildVocabularyProgressDto> Vocabularies { get; set; } = new();
}

/// <summary>
/// Request tổng hợp từ vựng theo danh sách các trang truyện mà bé đã chọn/đi qua.
/// </summary>
public class GenerateReadingVocabRequestDto
{
    public List<Guid> VisitedPageIds { get; set; } = new();
}
