using sketch_tale.Domain.Common;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Domain.Entities;

public class StoryPageCustom : BaseEntity
{
    public Guid StoryCustomId { get; set; }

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
    public StoryCustom StoryCustom { get; set; } = null!;
    public ICollection<CharacterSlotCustom> CharacterSlotCustoms { get; set; } = new List<CharacterSlotCustom>();
    public ICollection<VocabularyCustom> VocabularyCustoms { get; set; } = new List<VocabularyCustom>();

    // nếu trang này là trang chuyển tiếp, thì trang này sẽ chuyển hướng tới trang nào
    public ICollection<StoryPageChoiceCustom> OutgoingChoices { get; set; } = new List<StoryPageChoiceCustom>();

    // nếu trang này là trang đc chuyển hướng tới, thì trang trc đó của trang này là trang nào
    public ICollection<StoryPageChoiceCustom> IncomingChoices { get; set; } = new List<StoryPageChoiceCustom>();
}
