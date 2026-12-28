using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;

namespace sketch_tale.Application.DTOs
{
    public class AssignCharacterToRoleDto
    {
        public Guid StoryRoleTemplateId { get; set; }
        public Guid CharacterId { get; set; }
    }

    public class GenerateStoryRequestDto
    {
        public Guid? StoryTemplateId { get; set; }
        public Guid? StoryCustomId { get; set; }
        public Guid? ChildProfileId { get; set; }
    }

    public class GeneratedStoryDto : BaseFieldDto
    {
        public Guid ChildProfileId { get; set; }
        public StorySourceType SourceType { get; set; }
        public Guid? StoryTemplateId { get; set; }
        public Guid? StoryCustomId { get; set; }
        public Guid? LastPageTemplateId { get; set; }
        public Guid? LastPageCustomId { get; set; }
        public List<Guid> UnlockedEndingPageIds { get; set; } = new();
        public int LastPageRead { get; set; }
        public GeneratedStoryStatus Status { get; set; }
        public bool IsFavorite { get; set; }
    }

    public class GeneratedStoryDetailsDto : BaseFieldDto
    {
        public Guid ChildProfileId { get; set; }
        public StorySourceType SourceType { get; set; }
        public Guid? StoryTemplateId { get; set; }
        public Guid? StoryCustomId { get; set; }
        public Guid? LastPageTemplateId { get; set; }
        public Guid? LastPageCustomId { get; set; }
        public List<Guid> UnlockedEndingPageIds { get; set; } = new();
        public int LastPageRead { get; set; }
        public GeneratedStoryStatus Status { get; set; }
        public bool IsFavorite { get; set; }
        public List<UserStoryCharacterMappingDto> UserStoryCharacterMappings { get; set; } = new();
    }

    public class ChooseStoryChoiceRequestDto
    {
        public Guid ChoiceId { get; set; }
        public int DecisionTimeSeconds { get; set; }
    }

    public class GeneratedStorySlotDto
    {
        public Guid SlotId { get; set; }
        public Guid StoryRoleTemplateId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public StoryRoleType StoryRoleType { get; set; }
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float Scale { get; set; }
        public bool FlipHorizontal { get; set; }
        public Guid? CharacterId { get; set; }
        public string? CharacterName { get; set; }
        public string? ImageUrl { get; set; }
    }

    public class GeneratedStoryChoiceOptionDto
    {
        public Guid Id { get; set; }
        public Guid TargetPageId { get; set; }
        public string ChoiceText { get; set; } = string.Empty;
        public string? ChoiceAudioUrl { get; set; }
        public string? ChoiceIconUrl { get; set; }
        public int DisplayOrder { get; set; }
        public bool RequiredCanFly { get; set; }
        public bool RequiredCanSwim { get; set; }
        public bool IsAvailable { get; set; }
        public string? UnavailableReason { get; set; }
    }

    public class GeneratedStoryPageStateDto
    {
        public Guid GeneratedStoryId { get; set; }
        public StorySourceType SourceType { get; set; }
        public Guid StoryTemplateId { get; set; }
        public GeneratedStoryStatus StoryStatus { get; set; }
        public int LastPageRead { get; set; }
        public List<Guid> UnlockedEndingPageIds { get; set; } = new();

        public Guid PageId { get; set; }
        public int PageNumber { get; set; }
        public string? RawText { get; set; }
        public string? BackgroundUrl { get; set; }
        public string? AudioNarrationUrl { get; set; }
        public string? CompositionJson { get; set; }
        public bool IsStartPage { get; set; }
        public bool IsEndingPage { get; set; }
        public string? ChoicePromptText { get; set; }
        public string? ChoicePromptAudioUrl { get; set; }

        public List<GeneratedStorySlotDto> Slots { get; set; } = new();
        public List<GeneratedStoryChoiceOptionDto> Choices { get; set; } = new();
        public List<StoryQuizTemplateDto> Quizzes { get; set; } = new();
    }
}
