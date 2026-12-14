using sketch_tale.Domain.Common;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Domain.Entities;
public class RestrictedKeyword : BaseEntity
{
    public string Keyword { get; set; } = null!;
    public string? Description { get; set; }
    public ModerationAction Action { get; set; } = ModerationAction.Reject;
    public CommonStatus Status { get; set; } = CommonStatus.Draft;
}