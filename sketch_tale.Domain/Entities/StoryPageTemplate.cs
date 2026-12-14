using sketch_tale.Domain.Common;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Domain.Entities;

public class StoryPageTemplate : BaseEntity
{
    public Guid StoryTemplateId { get; set; }

    public int PageNumber { get; set; }
    public string? RawText { get; set; }
    public string? BackgroundUrl { get; set; }
    public string? AudioNarrationUrl { get; set; }
    public string? CompositionJson { get; set; }
    public bool IsStartPage { get; set; } = false;
    public bool IsEndingPage { get; set; } = false;
    public string? ChoicePromptText { get; set; }
    public string? ChoicePromptAudioUrl { get; set; }

    public CommonStatus Status { get; set; }

    // Navigation Properties
    public StoryTemplate StoryTemplate { get; set; } = null!;
    public ICollection<CharacterSlotTemplate> CharacterSlotTemplates { get; set; } = new List<CharacterSlotTemplate>();
    public ICollection<VocabularyTemplate> VocabularyTemplates { get; set; } = new List<VocabularyTemplate>();

    // nếu trang này là trang chuyển tiếp, thì trang này sẽ chuyển hướng tới trang nào
    public ICollection<StoryPageChoiceTemplate> OutgoingChoices { get; set; } = new List<StoryPageChoiceTemplate>();

    // nếu trang này là trang đc chuyển hướng tới, thì trang trc đó của trang này là trang nào
    public ICollection<StoryPageChoiceTemplate> IncomingChoices { get; set; } = new List<StoryPageChoiceTemplate>();
}
