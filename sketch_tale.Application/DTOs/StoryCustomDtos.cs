using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;

namespace sketch_tale.Application.DTOs;

// =========================================================================
// STORY CUSTOM
// =========================================================================
public class StoryCustomDto : BaseFieldDto
{
    public Guid EducationThemeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TargetAgeGroup AgeGroup { get; set; }
    public string CoverImageUrl { get; set; } = string.Empty;
    public int TotalPageNumbers { get; set; }
    public CommonStatus Status { get; set; }
}

public class CloneStoryTemplateToCustomDto
{
    public Guid StoryTemplateId { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
}

public class UpdateStoryCustomDto
{
    public Guid EducationThemeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CoverImageUrl { get; set; }
    public TargetAgeGroup AgeGroup { get; set; }
}

public class PublishStoryCustomDto
{
    /// <summary>
    /// Parent bắt buộc xác nhận chịu trách nhiệm toàn bộ nội dung truyện tự chỉnh sửa.
    /// </summary>
    public bool AcceptResponsibility { get; set; }

    /// <summary>
    /// Các bước xác nhận lại nội dung khi Parent có chỉnh sửa bất kỳ mục nào sau khi clone.
    /// </summary>
    public bool ConfirmStoryPages { get; set; }
    public bool ConfirmChoices { get; set; }
    public bool ConfirmVocabulary { get; set; }
    public bool ConfirmQuiz { get; set; }
}

// =========================================================================
// STORY ROLE CUSTOM
// =========================================================================
public class StoryRoleCustomDto : BaseFieldDto
{
    public Guid StoryCustomId { get; set; }
    public StoryRoleType StoryRoleType { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool AllowCustomCharacter { get; set; }
    public CharTypeCategory Category { get; set; }
    public bool CanFly { get; set; }
    public bool CanSwim { get; set; }
    public bool RequiresParentApproval { get; set; }
    public string? DefaultAssetUrl { get; set; }
    public CommonStatus Status { get; set; }
}

public class CreateStoryRoleCustomDto
{
    public StoryRoleType StoryRoleType { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool AllowCustomCharacter { get; set; } = false;
    public CharTypeCategory Category { get; set; }
    public bool CanFly { get; set; } = false;
    public bool CanSwim { get; set; } = false;
    public bool RequiresParentApproval { get; set; } = false;
    public string? DefaultAssetUrl { get; set; }
}

public class UpdateStoryRoleCustomDto
{
    public StoryRoleType StoryRoleType { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool AllowCustomCharacter { get; set; }
    public CharTypeCategory Category { get; set; }
    public bool CanFly { get; set; }
    public bool CanSwim { get; set; }
    public bool RequiresParentApproval { get; set; }
    public string? DefaultAssetUrl { get; set; }
    public CommonStatus Status { get; set; }
}

// =========================================================================
// STORY PAGE CUSTOM
// =========================================================================
public class StoryPageCustomDto : BaseFieldDto
{
    public Guid StoryCustomId { get; set; }
    public int PageNumber { get; set; }
    public string? RawText { get; set; }
    public string? BackgroundUrl { get; set; }
    public string? AudioNarrationUrl { get; set; }
    public string? CompositionJson { get; set; }
    public bool IsStartPage { get; set; }
    public bool IsEndingPage { get; set; }
    public string? ChoicePromptText { get; set; }
    public string? ChoicePromptAudioUrl { get; set; }
    public CommonStatus Status { get; set; }
    public List<StoryPageChoiceCustomDto> OutgoingChoices { get; set; } = new();
}

public class CreateStoryPageCustomDto
{
    public string? RawText { get; set; }
    public string? BackgroundUrl { get; set; }
    public string? CompositionJson { get; set; }
    public bool IsStartPage { get; set; } = false;
    public bool IsEndingPage { get; set; } = false;
    public string? ChoicePromptText { get; set; }
}

public class UpdateStoryPageCustomDto
{
    public int PageNumber { get; set; }
    public string? RawText { get; set; }
    public string? BackgroundUrl { get; set; }
    public string? CompositionJson { get; set; }
    public bool IsStartPage { get; set; }
    public bool IsEndingPage { get; set; }
    public string? ChoicePromptText { get; set; }
    public CommonStatus Status { get; set; }
}

public class ReorderCustomPagesDto
{
    public List<Guid> OrderedPageIds { get; set; } = new();
}

// =========================================================================
// CHARACTER SLOT CUSTOM
// =========================================================================
public class CharacterSlotCustomDto : BaseFieldDto
{
    public Guid StoryPageCustomId { get; set; }
    public Guid StoryRoleCustomId { get; set; }
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float Scale { get; set; }
    public bool FlipHorizontal { get; set; }
    public CommonStatus Status { get; set; }
}

public class CreateCharacterSlotCustomDto
{
    public Guid StoryRoleCustomId { get; set; }
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float Scale { get; set; } = 1.00f;
    public bool FlipHorizontal { get; set; } = false;
}

public class UpdateCharacterSlotCustomDto
{
    public Guid StoryRoleCustomId { get; set; }
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float Scale { get; set; }
    public bool FlipHorizontal { get; set; }
    public CommonStatus Status { get; set; }
}

// =========================================================================
// STORY PAGE CHOICE CUSTOM
// =========================================================================
public class StoryPageChoiceCustomDto : BaseFieldDto
{
    public Guid SourcePageId { get; set; }
    public Guid TargetPageId { get; set; }
    public string ChoiceText { get; set; } = string.Empty;
    public string? ChoiceAudioUrl { get; set; }
    public string? ChoiceIconUrl { get; set; }
    public int DisplayOrder { get; set; }
    public bool RequiredCanFly { get; set; }
    public bool RequiredCanSwim { get; set; }
}

public class CreateStoryPageChoiceCustomDto
{
    public Guid TargetPageId { get; set; }
    public string ChoiceText { get; set; } = string.Empty;
    public int DisplayOrder { get; set; } = 1;
    public bool RequiredCanFly { get; set; } = false;
    public bool RequiredCanSwim { get; set; } = false;
}

public class UpdateStoryPageChoiceCustomDto
{
    public Guid TargetPageId { get; set; }
    public string ChoiceText { get; set; } = string.Empty;
    public int DisplayOrder { get; set; } = 1;
    public bool RequiredCanFly { get; set; }
    public bool RequiredCanSwim { get; set; }
}

// =========================================================================
// VOCABULARY CUSTOM
// =========================================================================
public class VocabularyCustomDto : BaseFieldDto
{
    public Guid StoryPageCustomId { get; set; }
    public string WordVi { get; set; } = string.Empty;
    public string WordEn { get; set; } = string.Empty;
    public string Meaning { get; set; } = string.Empty;
    public string IPA { get; set; } = string.Empty;
    public string AudioUrlVi { get; set; } = string.Empty;
    public string AudioUrlEn { get; set; } = string.Empty;
}

public class CreateVocabularyCustomDto
{
    public string WordVi { get; set; } = string.Empty;
    public string WordEn { get; set; } = string.Empty;
    public string Meaning { get; set; } = string.Empty;
    public string IPA { get; set; } = string.Empty;
}

public class UpdateVocabularyCustomDto
{
    public string WordVi { get; set; } = string.Empty;
    public string WordEn { get; set; } = string.Empty;
    public string Meaning { get; set; } = string.Empty;
    public string IPA { get; set; } = string.Empty;
}

// =========================================================================
// STORY QUIZ CUSTOM
// =========================================================================
public class StoryQuizCustomDto : BaseFieldDto
{
    public Guid StoryPageCustomId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string? QuestionAudioUrl { get; set; }
    public string? QuestionPicUrl { get; set; }
    public List<string> Options { get; set; } = new();
    public int CorrectOptionIndex { get; set; }
    public CommonStatus Status { get; set; }
}

public class CreateStoryQuizCustomDto
{
    public string QuestionText { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public int CorrectOptionIndex { get; set; }
}

public class UpdateStoryQuizCustomDto
{
    public string QuestionText { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public int CorrectOptionIndex { get; set; }
    public CommonStatus Status { get; set; }
}
