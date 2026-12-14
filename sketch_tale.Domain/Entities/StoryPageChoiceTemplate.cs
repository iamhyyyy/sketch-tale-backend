using sketch_tale.Domain.Common;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Domain.Entities;

public class StoryPageChoiceTemplate : BaseEntity
{
    public Guid SourcePageId { get; set; }
    public Guid TargetPageId { get; set; }   

    public string ChoiceText { get; set; } = string.Empty;
    public string? ChoiceAudioUrl { get; set; }
    public string? ChoiceIconUrl { get; set; }
    public int DisplayOrder { get; set; } // đây là lựa chọn thứ mấy

    // nhân vật của hướng tiếp theo có khớp nhân vật bé chọn hay ko
    public bool RequiredCanFly { get; set; } = false;
    public bool RequiredCanSwim { get; set; } = false;

    public StoryPageTemplate SourcePage { get; set; } = null!;
    public StoryPageTemplate TargetPage { get; set; } = null!;
}
