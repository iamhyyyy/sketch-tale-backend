using sketch_tale.Domain.Common;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Domain.Entities;

public class StoryQuizCustom : BaseEntity
{
    public Guid StoryPageCustomId { get; set; }

    public string QuestionText { get; set; } = string.Empty;
    public string? QuestionAudioUrl { get; set; }
    public string? QuestionPicUrl { get; set; }
    public string OptionsJson { get; set; } = string.Empty;
    public int CorrectOptionIndex { get; set; }
    public CommonStatus Status { get; set; }

    // Navigation Properties
    public StoryPageCustom StoryPageCustom { get; set; } = null!;
}
