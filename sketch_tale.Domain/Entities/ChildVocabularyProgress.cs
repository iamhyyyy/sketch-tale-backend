using System.ComponentModel.DataAnnotations.Schema;
using sketch_tale.Domain.Common;

namespace sketch_tale.Domain.Entities;

public class ChildVocabularyProgress : BaseEntity
{
    public Guid ChildProfileId { get; set; }

    // 1 trong 2 cột dưới đây sẽ có giá trị tùy thuộc từ vựng là Template hay Custom
    public Guid? VocabularyTemplateId { get; set; }
    public Guid? VocabularyCustomId { get; set; }

    public int TotalListenCount { get; set; } = 0;
    public bool IsLearned { get; set; } = false;

    // Navigation Properties
    public ChildProfile Child { get; set; } = null!;
    public VocabularyTemplate? VocabularyTemplate { get; set; }
    public VocabularyCustom? VocabularyCustom { get; set; }

    // chỉ cần ChildVocabularyProgress.VocabularyId là đc, ko cần lọc if/else nữa
    [NotMapped]
    public Guid VocabularyId => VocabularyTemplateId ?? VocabularyCustomId!.Value;

    [NotMapped]
    public bool IsCustomVocabulary => VocabularyCustomId.HasValue;
}