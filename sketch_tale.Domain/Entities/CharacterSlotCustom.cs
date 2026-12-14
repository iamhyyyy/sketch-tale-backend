using sketch_tale.Domain.Common;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Domain.Entities;

public class CharacterSlotCustom : BaseEntity
{
    public Guid StoryPageCustomId { get; set; }
    public Guid StoryRoleCustomId { get; set; }

    public float PosX { get; set; }
    public float PosY { get; set; }
    public float Scale { get; set; } = 1.00f;
    public bool FlipHorizontal { get; set; } = false;
    public CommonStatus Status { get; set; }

    // Navigation Properties
    public StoryPageCustom StoryPageCustom { get; set; } = null!;
    public StoryRoleCustom StoryRoleCustom { get; set; } = null!;
}
