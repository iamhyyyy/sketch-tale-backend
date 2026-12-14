using sketch_tale.Domain.Common;
using sketch_tale.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace sketch_tale.Domain.Entities;

public class UserStoryCharacterMapping : BaseEntity
{
    public Guid GeneratedStoryId { get; set; }
    public Guid CharacterId { get; set; }
    // 1 trong 2 cột dưới đây sẽ có giá trị tùy thuộc truyện là Template hay Custom
    public Guid? StoryRoleTemplateId { get; set; }
    public Guid? StoryRoleCustomId { get; set; }

    public ParentApprovalStatus ParentApprovalStatus { get; set; }
    //depend on RequiresParentApproval in table StoryRoleTemplate
    //if false => NotRequired, if true => Pending

    // Navigation Properties
    public GeneratedStory GeneratedStory { get; set; } = null!;
    public StoryRoleTemplate? StoryRoleTemplate { get; set; }
    public StoryRoleCustom? StoryRoleCustom { get; set; }

    [NotMapped]
    public Guid StoryRoleId => StoryRoleTemplateId ?? StoryRoleCustomId!.Value;

    [NotMapped]
    public bool IsCustomRole => StoryRoleCustomId.HasValue;
}
