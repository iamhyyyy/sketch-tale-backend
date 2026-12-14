using sketch_tale.Domain.Common;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Domain.Entities;

public class ProhibitedTheme : BaseEntity
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public ModerationAction Action { get; set; } = ModerationAction.Reject;
    public CommonStatus Status { get; set; } = CommonStatus.Draft;
}
