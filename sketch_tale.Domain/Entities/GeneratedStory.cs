using System.ComponentModel.DataAnnotations.Schema;
using sketch_tale.Domain.Common;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Domain.Entities;

public enum StorySourceType
{
    Template = 1,
    Custom = 2
}

public class GeneratedStory : BaseEntity
{
    public Guid ChildProfileId { get; set; }
    public StorySourceType SourceType { get; set; }

    // 1 trong 2 cặp dưới đây sẽ có giá trị tùy theo SourceType
    public Guid? StoryTemplateId { get; set; }
    public Guid? StoryCustomId { get; set; }
    //sau này call chỗ này chỉ cần GeneratedStory.StoryId là đc

    public Guid? LastPageTemplateId { get; set; }
    public Guid? LastPageCustomId { get; set; }
    // tuongw tự như trên call GeneratedStory.LastPageId

    public string? UnlockedEndingPageIdsJson { get; set; }
    public bool IsFavorite { get; set; }
    public GeneratedStoryStatus Status { get; set; }
    public int LastPageRead { get; set; }

    // Navigation Properties
    public StoryTemplate? StoryTemplate { get; set; }
    public StoryCustom? StoryCustom { get; set; }

    public StoryPageTemplate? LastPageTemplate { get; set; }
    public StoryPageCustom? LastPageCustom { get; set; }

    public ICollection<UserStoryCharacterMapping> UserStoryCharacterMappings { get; set; } = new List<UserStoryCharacterMapping>();

    // Helper giúp tầng Application lấy ID nhanh mà không phải if/else nhiều chỗ
    [NotMapped]//chỉ tồn tại trong code, ko lưu db
    public Guid StoryId => SourceType == StorySourceType.Template
        ? StoryTemplateId!.Value
        : StoryCustomId!.Value;

    [NotMapped]
    public Guid? LastPageId => SourceType == StorySourceType.Template
        ? LastPageTemplateId
        : LastPageCustomId;
}