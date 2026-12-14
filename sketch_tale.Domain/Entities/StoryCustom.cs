
using sketch_tale.Domain.Common;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Domain.Entities;

public class StoryCustom : BaseEntity
{
    public Guid EducationThemeId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TargetAgeGroup AgeGroup { get; set; }
    public string CoverImageUrl { get; set; } = string.Empty;
    public int TotalPageNumbers { get; set; }
    public CommonStatus Status { get; set; }

    // Navigation Properties
    public EducationTheme EducationTheme { get; set; } = null!;
    public ICollection<StoryRoleCustom> StoryRoleCustoms { get; set; } = new List<StoryRoleCustom>();
    public ICollection<StoryPageCustom> StoryPageCustoms { get; set; } = new List<StoryPageCustom>();
    public ICollection<StoryQuizCustom> StoryQuizCustoms { get; set; } = new List<StoryQuizCustom>();
}
