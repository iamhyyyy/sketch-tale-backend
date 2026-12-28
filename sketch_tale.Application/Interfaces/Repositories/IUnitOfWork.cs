using sketch_tale.Domain.Interfaces;


namespace sketch_tale.Application.Interfaces.Repositories;
public interface IUnitOfWork : IDisposable
{
    IGenericRepository<T> Repository<T>() where T : class;
    Task<int> CompleteAsync();

    //thêm repo interface xún dứi
    IEducationThemeRepository EducationThemeRepository {  get; }
    ICreditCostRepository CreditCostRepository { get; }
    ISubscriptionPlanRepository SubscriptionPlanRepository { get; }
    ISubscriptionRepository SubscriptionRepository { get; }
    IAuditLogRepository AuditLogRepository { get; }
    IRestrictedKeywordRepository RestrictedKeywordRepository { get; }
    IProhibitedThemeRepository ProhibitedThemeRepository { get; }
    IContentReportRepository ContentReportRepository { get; }
    ICreditTransactionLogRepository CreditTransactionLogRepository { get; }
    ICharTypeRepository CharTypeRepository { get; }
    IUserStoryCharacterMappingRepository UserStoryCharacterMappingRepository { get; }
    IStoryTemplateRepository StoryTemplateRepository { get; }
    IStoryPageTemplateRepository StoryPageTemplateRepository { get; }
    IStoryPageChoiceTemplateRepository StoryPageChoiceTemplateRepository { get; }
    IStoryRoleTemplateRepository StoryRoleTemplateRepository { get; }
    ICharacterSlotTemplateRepository CharacterSlotTemplateRepository { get; }
    IVocabularyTemplateRepository VocabularyTemplateRepository { get; }
    IStoryQuizTemplateRepository StoryQuizTemplateRepository { get; }
    IChildProfileRepository ChildProfileRepository { get; }
    IParentProfileRepository ParentProfileRepository { get; }
    IPaymentTransactionRepository PaymentTransactionRepository { get; }
    IChildQuizAnswerRepository ChildQuizAnswerRepository { get; }
    IChildVocabularyProgressRepository ChildVocabularyProgressRepository { get; }
    IChildDailyUsageLogRepository ChildDailyUsageLogRepository { get; }
    IReadingLogRepository ReadingLogRepository { get; }
    IDrawingRepository DrawingRepository { get; }
    ICharacterRepository CharacterRepository { get; }
    IGeneratedStoryRepository GeneratedStoryRepository { get; }
    IAICharacterGenerateRepository AICharacterGenerateRepository { get; }
    IAdminDashboardRepository AdminDashboardRepository { get; }
    IStoryCustomRepository StoryCustomRepository { get; }
    IStoryRoleCustomRepository StoryRoleCustomRepository { get; }
    IStoryPageCustomRepository StoryPageCustomRepository { get; }
    ICharacterSlotCustomRepository CharacterSlotCustomRepository { get; }
    IStoryPageChoiceCustomRepository StoryPageChoiceCustomRepository { get; }
    IVocabularyCustomRepository VocabularyCustomRepository { get; }
    IStoryQuizCustomRepository StoryQuizCustomRepository { get; }
}
