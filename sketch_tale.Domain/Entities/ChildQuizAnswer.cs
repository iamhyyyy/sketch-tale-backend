using System.ComponentModel.DataAnnotations.Schema;
using sketch_tale.Domain.Common;

namespace sketch_tale.Domain.Entities;

public class ChildQuizAnswer : BaseEntity
{
    public Guid ChildProfileId { get; set; }
    public Guid ReadingLogId { get; set; }

    // 1 trong 2 cột dưới đây sẽ có giá trị tùy thuộc quiz là Template hay Custom
    public Guid? StoryQuizTemplateId { get; set; }
    public Guid? StoryQuizCustomId { get; set; }

    public int QuizScore { get; set; } = 0;
    public int SelectedOptionIndex { get; set; }
    public bool IsCorrect { get; set; }
    public int ResponseTimeSeconds { get; set; } = 0;

    // Navigation Properties
    public ChildProfile Child { get; set; } = null!;
    public ReadingLog ReadingLog { get; set; } = null!;
    public StoryQuizTemplate? StoryQuizTemplate { get; set; }
    public StoryQuizCustom? StoryQuizCustom { get; set; }

    // gọi ChildQuizAnswer.StoryQuizId là đc
    [NotMapped]
    public Guid StoryQuizId => StoryQuizTemplateId ?? StoryQuizCustomId!.Value;

    [NotMapped]
    public bool IsCustomQuiz => StoryQuizCustomId.HasValue;
}