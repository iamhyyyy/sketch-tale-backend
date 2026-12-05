using System;
using System.Collections.Generic;

namespace sketch_tale.Application.DTOs
{
    public class ChildProfileDto : BaseFieldDto
    {
        //public Guid ChildProfileId { get; set; }
        public Guid ParentProfileId { get; set; }
        public string NickName { get; set; } = string.Empty;
        public bool? Gender { get; set; }
        public string TargetAgeGroup { get; set; } = string.Empty;
        public string ReadingLevel { get; set; } = string.Empty;
        public int DailyTimeLimit { get; set; }
        public int RemainingTimeLimit { get; set; }
        public int DailyCharacterLimit { get; set; }
        public int RemainingCharacterLimit { get; set; }

        public ICollection<EducationThemeDto> AllowedThemes { get; set; } = new List<EducationThemeDto>();
        public ICollection<StoryTemplateDto> StoryTemplateRecommends { get; set; } = new List<StoryTemplateDto>();
    }

    public class UpdateChildProfileDto
    {
        public string? NickName { get; set; }
        public bool? Gender { get; set; }
        public string? TargetAgeGroup { get; set; }
        public string? ReadingLevel { get; set; }
        public int? DailyTimeLimit { get; set; }
        public int? RemainingTimeLimit { get; set; }
        public int? DailyCharacterLimit { get; set; }
        public int? RemainingCharacterLimit { get; set; }
    }

    public class UpdateChildAllowedThemesDto
    {
        public List<Guid> ThemeIds { get; set; } = new List<Guid>();
    }

    public class UpdateChildStoryRecommendsDto
    {
        public List<Guid> StoryTemplateIds { get; set; } = new List<Guid>();
    }
}
