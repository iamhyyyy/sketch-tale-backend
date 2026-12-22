using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sketch_tale.Application.DTOs
{
    //STORY TEMPLATE
    public class CreateStoryTemplateDto
    {
        public Guid EducationThemeId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? CoverImageUrl { get; set; }
        public TargetAgeGroup AgeGroup { get; set; }
    }
    public class StoryTemplateDto : BaseFieldDto
    {
        public Guid EducationThemeId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public TargetAgeGroup AgeGroup { get; set; }
        public string CoverImageUrl { get; set; } = string.Empty;
        public int TotalPageNumbers { get; set; }
        public CommonStatus Status { get; set; }
    }
    public class UpdateStoryTemplateDto
    {
        public Guid EducationThemeId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? CoverImageUrl { get; set; }
        public TargetAgeGroup AgeGroup { get; set; }
        public CommonStatus Status { get; set; }
    }
    //STORY PAGE TEMPLATE
    public class StoryPageTemplateDto : BaseFieldDto
    {
        public Guid StoryTemplateId { get; set; }
        public int PageNumber { get; set; } // chỉ là thứ tự hiển thị trong màn soạn, KHÔNG phải thứ tự đọc
        public string? RawText { get; set; }
        public string? BackgroundUrl { get; set; }
        public string? AudioNarrationUrl { get; set; }
        public string? CompositionJson { get; set; }
        public bool IsStartPage { get; set; }
        public bool IsEndingPage { get; set; }
        public string? ChoicePromptText { get; set; }
        public string? ChoicePromptAudioUrl { get; set; }
        public CommonStatus Status { get; set; }
        // Chỉ có dữ liệu ở API lấy chi tiết 1 trang (GET page/{id})
        public List<StoryPageChoiceTemplateDto> OutgoingChoices { get; set; } = new();
    }
    public class CreateStoryPageTemplateDto
    {
        public string? RawText { get; set; }
        public string? BackgroundUrl { get; set; }
        public string? CompositionJson { get; set; }
        public bool IsStartPage { get; set; } = false; // trang đầu tiên của truyện sẽ tự động là trang bắt đầu
        public bool IsEndingPage { get; set; } = false;
        public string? ChoicePromptText { get; set; }
    }
    public class UpdateStoryPageTemplateDto
    {
        public string? RawText { get; set; }
        public string? BackgroundUrl { get; set; }
        public string? CompositionJson { get; set; }
        // null = giữ nguyên status cũ (tránh multipart form thiếu field làm hạ trang Active về Draft)
        public CommonStatus? Status { get; set; }
        // null = giữ nguyên giá trị cũ (tránh multipart form không gửi field làm mất cờ)
        public bool? IsStartPage { get; set; }
        public bool? IsEndingPage { get; set; }
        // null = giữ nguyên, chuỗi rỗng = xoá câu hỏi rẽ nhánh
        public string? ChoicePromptText { get; set; }
    }
    //STORY PAGE CHOICE TEMPLATE
    public class StoryPageChoiceTemplateDto : BaseFieldDto
    {
        public Guid SourcePageId { get; set; }
        public Guid TargetPageId { get; set; }
        public int TargetPagePageNumber { get; set; }
        public string ChoiceText { get; set; } = string.Empty;
        public string? ChoiceAudioUrl { get; set; }
        public string? ChoiceIconUrl { get; set; }
        public int DisplayOrder { get; set; }
        public bool RequiredCanFly { get; set; }
        public bool RequiredCanSwim { get; set; }
    }
    public class CreateStoryPageChoiceTemplateDto
    {
        public Guid TargetPageId { get; set; }
        public string ChoiceText { get; set; } = string.Empty;
        public string? ChoiceAudioUrl { get; set; }
        public string? ChoiceIconUrl { get; set; }
        public int? DisplayOrder { get; set; }
        public bool RequiredCanFly { get; set; } = false;
        public bool RequiredCanSwim { get; set; } = false;
    }
    public class UpdateStoryPageChoiceTemplateDto
    {
        public Guid? TargetPageId { get; set; }
        public string? ChoiceText { get; set; }
        public string? ChoiceAudioUrl { get; set; }
        public string? ChoiceIconUrl { get; set; }
        public int? DisplayOrder { get; set; }
        public bool? RequiredCanFly { get; set; }
        public bool? RequiredCanSwim { get; set; }
    }
    public class StoryGraphNodeDto
    {
        public Guid PageId { get; set; }
        public int PageNumber { get; set; }
        public string? RawText { get; set; }
        public string? BackgroundUrl { get; set; }
        public bool IsStartPage { get; set; }
        public bool IsEndingPage { get; set; }
        public string? ChoicePromptText { get; set; }
        public CommonStatus Status { get; set; }
        public List<StoryPageChoiceTemplateDto> OutgoingChoices { get; set; } = new();
    }
    public class StoryGraphDto
    {
        public Guid StoryTemplateId { get; set; }
        public string Title { get; set; } = string.Empty;
        public bool IsGraphValid { get; set; }
        public List<string> ValidationWarnings { get; set; } = new();
        public List<StoryGraphNodeDto> Nodes { get; set; } = new();
    }
    public class ReorderStoryPagesDto
    {
        public List<Guid> OrderedPageIds { get; set; } = new();
    }
    //STORY ROLE TEMPLATE
    public class StoryRoleTemplateDto : BaseFieldDto
    {
        public Guid StoryTemplateId { get; set; }
        public StoryRoleType StoryRoleType { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool AllowCustomCharacter { get; set; }
        public bool RequiresParentApproval { get; set; }
        public string? DefaultAssetUrl { get; set; }
        public CharTypeCategory Category { get; set; }
        public bool CanFly { get; set; } = false;
        public bool CanSwim { get; set; } = false;
        public CommonStatus Status { get; set; }
    }
    public class CreateStoryRoleTemplateDto
    {
        public StoryRoleType StoryRoleType { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool AllowCustomCharacter { get; set; } = true;
        public bool RequiresParentApproval { get; set; } = false; // Sensitive Role flag
        public string? DefaultAssetUrl { get; set; }
        public CharTypeCategory Category { get; set; }
        public bool CanFly { get; set; } = false;
        public bool CanSwim { get; set; } = false;
    }
    public class UpdateStoryRoleTemplateDto
    {
        public StoryRoleType StoryRoleType { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool AllowCustomCharacter { get; set; }
        public bool RequiresParentApproval { get; set; }
        public string? DefaultAssetUrl { get; set; }
        public CharTypeCategory Category { get; set; }
        public bool CanFly { get; set; } = false;
        public bool CanSwim { get; set; } = false;
        public CommonStatus Status { get; set; }
    }
    //CHARACTER SLOT TEMPLATE
    public class CharacterSlotTemplateDto : BaseFieldDto
    {
        public Guid StoryPageTemplateId { get; set; }
        public Guid StoryRoleTemplateId { get; set; }
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float Scale { get; set; }
        public bool FlipHorizontal { get; set; }
        public CommonStatus Status { get; set; }
    }
    public class CreateCharacterSlotTemplateDto
    {
        public Guid StoryRoleTemplateId { get; set; }
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float Scale { get; set; } = 1.00f;
        public bool FlipHorizontal { get; set; } = false;
    }
    public class UpdateCharacterSlotTemplateDto
    {
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float Scale { get; set; } = 1.00f;
        public bool FlipHorizontal { get; set; } = false;
        public CommonStatus Status { get; set; }
    }
    //VOCABULARY TEMPLATE
    public class VocabularyTemplateDto : BaseFieldDto
    {
        public Guid StoryPageTemplateId { get; set; }
        public string WordVi { get; set; } = string.Empty;
        public string Meaning { get; set; } = string.Empty;
        public string? AudioUrl { get; set; }
    }
    public class CreateVocabularyTemplateDto
    {
        public string WordVi { get; set; } = string.Empty;
        public string Meaning { get; set; } = string.Empty;
        public string? AudioUrl { get; set; }
    }
    public class UpdateVocabularyTemplateDto
    {
        public string WordVi { get; set; } = string.Empty;
        public string Meaning { get; set; } = string.Empty;
        public string? AudioUrl { get; set; }
    }
    //STORY QUIZ TEMPLATE
    public class StoryQuizTemplateDto : BaseFieldDto
    {
        public Guid StoryPageTemplateId { get; set; } // quiz giờ gắn theo trang
        public string QuestionText { get; set; } = string.Empty;
        public string? QuestionAudioUrl { get; set; }
        public string? QuestionPicUrl { get; set; }
        public string OptionsJson { get; set; } = string.Empty;
        public List<string> Options { get; set; } = new();
        public int CorrectOptionIndex { get; set; }
        public CommonStatus Status { get; set; }
    }
    public class CreateStoryQuizTemplateDto
    {
        public string QuestionText { get; set; } = string.Empty;
        public string? QuestionPicUrl { get; set; }
        public List<string> Options { get; set; } = new(); // FE gửi list, BE convert sang JSON
        public int CorrectOptionIndex { get; set; }
    }
    public class UpdateStoryQuizTemplateDto
    {
        public string QuestionText { get; set; } = string.Empty;
        public string? QuestionPicUrl { get; set; }
        public List<string> Options { get; set; } = new();
        public int CorrectOptionIndex { get; set; }
        public CommonStatus Status { get; set; }
    }
    //PUBLISH
    public class PublishStoryResultDto
    {
        public Guid StoryTemplateId { get; set; }
        public string Title { get; set; } = string.Empty;
        public CommonStatus Status { get; set; }
        public string Message { get; set; } = string.Empty;
        public int TotalPages { get; set; }
        public int PublishedPagesCount { get; set; }
        public int PublishedRolesCount { get; set; }
        public int PublishedSlotsCount { get; set; }
        public int PublishedQuizzesCount { get; set; }
    }

}
