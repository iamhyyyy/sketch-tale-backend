using System.ComponentModel.DataAnnotations;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Application.DTOs;

public class UserStoryCharacterMappingDto : BaseFieldDto
{
    public Guid GeneratedStoryId { get; set; }
    public Guid CharacterId { get; set; }

    public Guid? StoryRoleTemplateId { get; set; }
    public Guid? StoryRoleCustomId { get; set; }

    // Map từ 2 property [NotMapped] của Entity để FE dùng
    public Guid? StoryRoleId { get; set; }
    public bool IsCustomRole { get; set; }

    public ParentApprovalStatus ParentApprovalStatus { get; set; }
}

public class CreateUserStoryCharacterMappingDto : IValidatableObject
{
    public required Guid GeneratedStoryId { get; set; }
    public required Guid CharacterId { get; set; }

    public Guid? StoryRoleTemplateId { get; set; }
    public Guid? StoryRoleCustomId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hasTemplate = StoryRoleTemplateId.HasValue && StoryRoleTemplateId != Guid.Empty;
        var hasCustom = StoryRoleCustomId.HasValue && StoryRoleCustomId != Guid.Empty;

        // Chỉ hợp lệ khi có đúng 1 trong 2 (không được cùng có hoặc cùng null)
        if (hasTemplate == hasCustom)
        {
            yield return new ValidationResult(
                "Phải truyền đúng một trong hai: StoryRoleTemplateId hoặc StoryRoleCustomId.",
                new[] { nameof(StoryRoleTemplateId), nameof(StoryRoleCustomId) });
        }
    }
}

public class UpdateUserStoryCharacterMappingDto : IValidatableObject
{
    public Guid? CharacterId { get; set; }
    public Guid? StoryRoleTemplateId { get; set; }
    public Guid? StoryRoleCustomId { get; set; }
    public ParentApprovalStatus? ParentApprovalStatus { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Khi update, nếu có truyền role thì cũng không được truyền cả 2 cùng lúc
        if (StoryRoleTemplateId.HasValue && StoryRoleCustomId.HasValue)
        {
            yield return new ValidationResult(
                "Không thể gán đồng thời cả StoryRoleTemplateId và StoryRoleCustomId.",
                new[] { nameof(StoryRoleTemplateId), nameof(StoryRoleCustomId) });
        }
    }
}