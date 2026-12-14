using sketch_tale.Domain.Common;

namespace sketch_tale.Domain.Entities;

public class ReadingLog : BaseEntity
{
    public Guid ChildProfileId { get; set; }
    public Guid GeneratedStoryId { get; set; }
    public Guid StoryPageChoiceTemplateId { get; set; }

    public bool IsCompleted { get; set; }
    public int DecisionTimeSeconds { get; set; }//thời gian bé ra quyết định chọn hướng nào
    public int ReadDurationSeconds { get; set; }

    // Navigation Properties
    public ICollection<ChildQuizAnswer> ChildQuizAnswers { get; set; } = new List<ChildQuizAnswer>();
}
