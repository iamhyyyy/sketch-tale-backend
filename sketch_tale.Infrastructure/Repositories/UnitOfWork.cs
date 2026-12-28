

using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Interfaces;
using sketch_tale.Infrastructure.Data;
using System.Collections;

namespace sketch_tale.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private Hashtable? _repositories;

    //Khai báo IRepo
    private IEducationThemeRepository _educationThemeRepository = null!;
    private ICreditCostRepository _creditCostRepository = null!;
    private ISubscriptionPlanRepository _subscriptionPlanRepository = null!;
    private ISubscriptionRepository _subscriptionRepository = null!;
    private IAuditLogRepository _auditLogRepository = null!;
    private IRestrictedKeywordRepository _restrictedKeywordRepository = null!;
    private IProhibitedThemeRepository _prohibitedThemeRepository = null!;
    private IContentReportRepository _contentReportRepository = null!;
    private ICreditTransactionLogRepository _creditTransactionLogRepository = null!;
    private ICharTypeRepository _charTypeRepository = null!;
    private IUserStoryCharacterMappingRepository _userStoryCharacterMappingRepository = null!;
    private IStoryTemplateRepository _storyTemplateRepository = null!;
    private IStoryPageTemplateRepository _storyPageTemplateRepository = null!;
    private IStoryPageChoiceTemplateRepository _storyPageChoiceTemplateRepository = null!;
    private IStoryRoleTemplateRepository _storyRoleTemplateRepository = null!;
    private ICharacterSlotTemplateRepository _characterSlotTemplateRepository = null!;
    private IStoryQuizTemplateRepository _storyQuizTemplateRepository = null!;
    private IVocabularyTemplateRepository _vocabularyTemplateRepository = null!;
    private IParentProfileRepository _parentProfileRepository = null!;
    private IChildProfileRepository _childProfileRepository = null!;
    private IPaymentTransactionRepository _paymentTransactionRepository = null!;
    private IChildQuizAnswerRepository _childQuizAnswerRepository = null!;
    private IChildVocabularyProgressRepository _childVocabularyProgressRepository = null!;
    private IChildDailyUsageLogRepository _childDailyUsageLogRepository = null!;
    private IReadingLogRepository _readingLogRepository = null!;
    private IDrawingRepository _drawingRepository = null!;
    private ICharacterRepository _characterRepository = null!;
    private IGeneratedStoryRepository _generatedStoryRepository = null!;
    private IAICharacterGenerateRepository _aICharacterGenerateRepository = null!;
    private IAdminDashboardRepository _adminDashboardRepository = null!;
    private IStoryCustomRepository _storyCustomRepository = null!;
    private IStoryRoleCustomRepository _storyRoleCustomRepository = null!;
    private IStoryPageCustomRepository _storyPageCustomRepository = null!;
    private ICharacterSlotCustomRepository _characterSlotCustomRepository = null!;
    private IStoryPageChoiceCustomRepository _storyPageChoiceCustomRepository = null!;
    private IVocabularyCustomRepository _vocabularyCustomRepository = null!;
    private IStoryQuizCustomRepository _storyQuizCustomRepository = null!;
    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public IGenericRepository<T> Repository<T>() where T : class
    {
        _repositories ??= new Hashtable();

        var type = typeof(T).Name;

        if (!_repositories.ContainsKey(type))
        {
            var repositoryType = typeof(GenericRepository<>);
            var repositoryInstance =
                Activator.CreateInstance(repositoryType.MakeGenericType(typeof(T)), _context);

            _repositories.Add(type, repositoryInstance);
        }

        return (IGenericRepository<T>)_repositories[type]!;
    }

    //thêm IRepo ở đây
    public IEducationThemeRepository EducationThemeRepository => _educationThemeRepository ??= new EducationThemeRepository(_context);
    public ICreditCostRepository CreditCostRepository => _creditCostRepository ??= new CreditCostRepository(_context);
    public ISubscriptionPlanRepository SubscriptionPlanRepository => _subscriptionPlanRepository ??= new SubscriptionPlanRepository(_context);
    public ISubscriptionRepository SubscriptionRepository => _subscriptionRepository ??= new SubscriptionRepository(_context);
    public IAuditLogRepository AuditLogRepository => _auditLogRepository ??= new AuditLogRepository(_context);
    public IRestrictedKeywordRepository RestrictedKeywordRepository => _restrictedKeywordRepository ??= new RestrictedKeywordRepository(_context);
    public IProhibitedThemeRepository ProhibitedThemeRepository => _prohibitedThemeRepository ??= new ProhibitedThemeRepository(_context);
    public IContentReportRepository ContentReportRepository => _contentReportRepository ??= new ContentReportRepository(_context);
    public ICreditTransactionLogRepository CreditTransactionLogRepository => _creditTransactionLogRepository ??= new CreditTransactionLogRepository(_context);
    public ICharTypeRepository CharTypeRepository => _charTypeRepository ??= new CharTypeRepository(_context);
    public IUserStoryCharacterMappingRepository UserStoryCharacterMappingRepository => _userStoryCharacterMappingRepository ??= new UserStoryCharacterMappingRepository(_context);
    public IStoryTemplateRepository StoryTemplateRepository => _storyTemplateRepository ??= new StoryTemplateRepository(_context);
    public IStoryPageTemplateRepository StoryPageTemplateRepository => _storyPageTemplateRepository ??= new StoryPageTemplateRepository(_context);
    public IStoryPageChoiceTemplateRepository StoryPageChoiceTemplateRepository => _storyPageChoiceTemplateRepository ??= new StoryPageChoiceTemplateRepository(_context);
    public IParentProfileRepository ParentProfileRepository => _parentProfileRepository ??= new ParentProfileRepository(_context);
    public IChildProfileRepository ChildProfileRepository => _childProfileRepository ??= new ChildProfileRepository(_context);
    public IStoryRoleTemplateRepository StoryRoleTemplateRepository => _storyRoleTemplateRepository ??= new StoryRoleTemplateRepository(_context);
    public ICharacterSlotTemplateRepository CharacterSlotTemplateRepository => _characterSlotTemplateRepository ??= new CharacterSlotTemplateRepository(_context);
    public IVocabularyTemplateRepository VocabularyTemplateRepository => _vocabularyTemplateRepository ??= new VocabularyTemplateRepository(_context);
    public IStoryQuizTemplateRepository StoryQuizTemplateRepository => _storyQuizTemplateRepository ??= new StoryQuizTemplateRepository(_context);
    public IPaymentTransactionRepository PaymentTransactionRepository => _paymentTransactionRepository ??= new PaymentTransactionRepository(_context);
    public IChildQuizAnswerRepository ChildQuizAnswerRepository => _childQuizAnswerRepository ??= new ChildQuizAnswerRepository(_context);
    public IChildVocabularyProgressRepository ChildVocabularyProgressRepository => _childVocabularyProgressRepository ??= new ChildVocabularyProgressRepository(_context);
    public IChildDailyUsageLogRepository ChildDailyUsageLogRepository => _childDailyUsageLogRepository ??= new ChildDailyUsageLogRepository(_context);
    public IReadingLogRepository ReadingLogRepository => _readingLogRepository ??= new ReadingLogRepository(_context);

    public IDrawingRepository DrawingRepository => _drawingRepository ??= new DrawingRepository(_context);
    public ICharacterRepository CharacterRepository => _characterRepository ??= new CharacterRepository(_context);
    public IGeneratedStoryRepository GeneratedStoryRepository => _generatedStoryRepository ??= new GeneratedStoryRepository(_context);
    public IAICharacterGenerateRepository AICharacterGenerateRepository => _aICharacterGenerateRepository ??= new AICharacterGenerateRepository(_context);
    public IAdminDashboardRepository AdminDashboardRepository => _adminDashboardRepository ??= new AdminDashboardRepository(_context);
    public IStoryCustomRepository StoryCustomRepository => _storyCustomRepository ??= new StoryCustomRepository(_context);
    public IStoryRoleCustomRepository StoryRoleCustomRepository => _storyRoleCustomRepository ??= new StoryRoleCustomRepository(_context);
    public IStoryPageCustomRepository StoryPageCustomRepository => _storyPageCustomRepository ??= new StoryPageCustomRepository(_context);
    public ICharacterSlotCustomRepository CharacterSlotCustomRepository => _characterSlotCustomRepository ??= new CharacterSlotCustomRepository(_context);
    public IStoryPageChoiceCustomRepository StoryPageChoiceCustomRepository => _storyPageChoiceCustomRepository ??= new StoryPageChoiceCustomRepository(_context);
    public IVocabularyCustomRepository VocabularyCustomRepository => _vocabularyCustomRepository ??= new VocabularyCustomRepository(_context);
    public IStoryQuizCustomRepository StoryQuizCustomRepository => _storyQuizCustomRepository ??= new StoryQuizCustomRepository(_context);

    public async Task<int> CompleteAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
