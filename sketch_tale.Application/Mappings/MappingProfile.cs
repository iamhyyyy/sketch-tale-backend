using AutoMapper;
using sketch_tale.Application.DTOs;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Application.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // EducationTheme
        CreateMap<EducationTheme, EducationThemeDto>().ReverseMap();
        CreateMap<CreateEducationThemeDto, EducationTheme>();
        CreateMap<UpdateEducationThemeDto, EducationTheme>();

        // CreditCost
        CreateMap<CreditCost, CreditCostDto>().ReverseMap();
        CreateMap<CreateCreditCostDto, CreditCost>();
        CreateMap<UpdateCreditCostDto, CreditCost>();

        // SubscriptionPlan
        CreateMap<SubscriptionPlan, SubscriptionPlanDto>().ReverseMap();
        CreateMap<CreateSubscriptionPlanDto, SubscriptionPlan>();
        CreateMap<UpdateSubscriptionPlanDto, SubscriptionPlan>();

        // Subscription
        CreateMap<Subscription, SubscriptionDto>().ReverseMap();
        CreateMap<CreateSubscriptionDto, Subscription>();
        CreateMap<UpdateSubscriptionDto, Subscription>();

        // AuditLog
        CreateMap<AuditLog, AuditLogDto>().ReverseMap();

        // RestrictedKeyword
        CreateMap<RestrictedKeyword, RestrictedKeywordDto>().ReverseMap();
        CreateMap<CreateRestrictedKeywordDto, RestrictedKeyword>();
        CreateMap<UpdateRestrictedKeywordDto, RestrictedKeyword>();

        // ProhibitedTheme
        CreateMap<ProhibitedTheme, ProhibitedThemeDto>().ReverseMap();
        CreateMap<CreateProhibitedThemeDto, ProhibitedTheme>();
        CreateMap<UpdateProhibitedThemeDto, ProhibitedTheme>();

        // ContentReport
        CreateMap<ContentReport, ContentReportDto>().ReverseMap();
        CreateMap<CreateContentReportDto, ContentReport>();
        CreateMap<UpdateContentReportDto, ContentReport>();

        // CreditTransactionLog
        CreateMap<CreditTransactionLog, CreditTransactionLogDto>().ReverseMap();
        CreateMap<CreateCreditTransactionLogDto, CreditTransactionLog>();
        CreateMap<UpdateCreditTransactionLogDto, CreditTransactionLog>();

        // CharType
        CreateMap<CharType, CharTypeDto>().ReverseMap();
        CreateMap<CreateCharTypeDto, CharType>();
        CreateMap<UpdateCharTypeDto, CharType>();

        // UserStoryCharacterMapping
        CreateMap<UserStoryCharacterMapping, UserStoryCharacterMappingDto>().ReverseMap();
        CreateMap<CreateUserStoryCharacterMappingDto, UserStoryCharacterMapping>();
        CreateMap<UpdateUserStoryCharacterMappingDto, UserStoryCharacterMapping>();

        // Auth & User
        CreateMap<RegisterParentDto, User>()
            .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.Username))
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore());

        CreateMap<RegisterChildDto, User>()
            .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.Username))
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore());

        CreateMap<User, UserProfileDto>()
            .ForMember(dest => dest.Username, opt => opt.MapFrom(src => src.UserName))
            .ForMember(dest => dest.Role, opt => opt.Ignore())
            .ForMember(dest => dest.ParentProfile, opt => opt.Ignore())
            .ForMember(dest => dest.ChildProfile, opt => opt.Ignore())
            .ForMember(dest => dest.ContentManagerProfile, opt => opt.Ignore());

        CreateMap<ContentManagerProfile, ContentManagerProfileDto>().ReverseMap();

        // ParentProfile & ChildProfile
        CreateMap<ParentProfile, ParentProfileDto>()
            .ForMember(dest => dest.CurrentPlan, opt => opt.MapFrom(src => src.SubscriptionPlan != null ? src.SubscriptionPlan.Name : "Free"))
            .ReverseMap();

        //StoryTemplate
        CreateMap<StoryTemplate, StoryTemplateDto>();
        CreateMap<CreateStoryTemplateDto, StoryTemplate>();
        CreateMap<UpdateStoryTemplateDto, StoryTemplate>();

        //Story_PAGE_Template
        CreateMap<CreateStoryPageTemplateDto, StoryPageTemplate>();
        CreateMap<UpdateStoryPageTemplateDto, StoryPageTemplate>();
        CreateMap<StoryPageTemplate, StoryPageTemplateDto>();

        //Story_ROLE_Template
        CreateMap<CreateStoryRoleTemplateDto, StoryRoleTemplate>();
        CreateMap<UpdateStoryRoleTemplateDto, StoryRoleTemplate>();
        CreateMap<StoryRoleTemplate, StoryRoleTemplateDto>();

        //Character_SLOT_Template
        CreateMap<CreateCharacterSlotTemplateDto, CharacterSlotTemplate>();
        CreateMap<UpdateCharacterSlotTemplateDto, CharacterSlotTemplate>();
        CreateMap<CharacterSlotTemplate, CharacterSlotTemplateDto>();

        //Story_QUIZ_Template
        CreateMap<CreateStoryQuizTemplateDto, StoryQuizTemplate>()
            .ForMember(dest => dest.OptionsJson, opt => opt.MapFrom(src => System.Text.Json.JsonSerializer.Serialize(src.Options, (System.Text.Json.JsonSerializerOptions?)null)));
        CreateMap<UpdateStoryQuizTemplateDto, StoryQuizTemplate>()
            .ForMember(dest => dest.OptionsJson, opt => opt.MapFrom(src => System.Text.Json.JsonSerializer.Serialize(src.Options, (System.Text.Json.JsonSerializerOptions?)null)));
        CreateMap<StoryQuizTemplate, StoryQuizTemplateDto>()
            .AfterMap((src, dest) =>
            {
                if (!string.IsNullOrWhiteSpace(src.OptionsJson))
                {
                    try
                    {
                        dest.Options = System.Text.Json.JsonSerializer.Deserialize<List<string>>(src.OptionsJson) ?? new List<string>();
                    }
                    catch
                    {
                        dest.Options = new List<string>();
                    }
                }
            });

        //Vocabulary_Template
        CreateMap<CreateVocabularyTemplateDto, VocabularyTemplate>();
        CreateMap<UpdateVocabularyTemplateDto, VocabularyTemplate>();
        CreateMap<VocabularyTemplate, VocabularyTemplateDto>();

        CreateMap<RegisterChildDto, ChildProfile>();

        //ChildProfile
        CreateMap<ChildProfile, ChildProfileDto>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.User != null ? src.User.Gender : null))
            .ForMember(dest => dest.TargetAgeGroup, opt => opt.MapFrom(src => src.TargetAgeGroup.ToString()))
            .ForMember(dest => dest.ReadingLevel, opt => opt.MapFrom(src => src.ReadingLevel.ToString()))       
            .ReverseMap()
            .ForMember(dest => dest.TargetAgeGroup, opt => opt.MapFrom(src => Enum.Parse<TargetAgeGroup>(src.TargetAgeGroup)))
            .ForMember(dest => dest.ReadingLevel, opt => opt.MapFrom(src => Enum.Parse<ReadingLevel>(src.ReadingLevel)));
        CreateMap<UpdateChildProfileDto, ChildProfile>()
            .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

        CreateMap<UpdateParentProfileDto, ParentProfile>()
            .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

        //ChildQuizAnswer
        CreateMap<CreateChildQuizAnswerDto, ChildQuizAnswer>();
        CreateMap<ChildQuizAnswer, ChildQuizAnswerDto>().ReverseMap();
        CreateMap<ChildQuizAnswer, SubmitQuizAnswerResponseDto>().ReverseMap();

        //ChildVocabularyProgress
        CreateMap<ChildVocabularyProgress, ChildVocabularyProgressDto>().ReverseMap();

        //ChildDailyUsageLog
        CreateMap<ChildDailyUsageLog, ChildDailyUsageLogDto>().ReverseMap();

        //ReadingLog
        CreateMap<ReadingLog, ReadingLogDto>().ReverseMap();
        CreateMap<ReadingLog, CompletedReadingLogDto>().ReverseMap();


        CreateMap<CharType, AiAllowedCharTypeDto>();

        // Character Approval
        CreateMap<Character, CharacterApprovalDto>()
            .ForMember(dest => dest.CharacterId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.CharacterName, opt => opt.MapFrom(src => src.Name))
            .ForMember(dest => dest.ChildNickName, opt => opt.MapFrom(src => src.ChildProfile != null ? src.ChildProfile.NickName : string.Empty))
            .ForMember(dest => dest.OriginalDrawingUrl, opt => opt.MapFrom(src => src.AICharacterGenerate != null && src.AICharacterGenerate.Drawing != null ? src.AICharacterGenerate.Drawing.OriginalImageUrl : string.Empty))
            .ForMember(dest => dest.AiPromptUsed, opt => opt.MapFrom(src => src.AICharacterGenerate != null ? src.AICharacterGenerate.AIPromptUsed : null));

        // GeneratedStory
        CreateMap<GeneratedStory, GeneratedStoryDto>();
        // UserStoryCharacterMappings tự map qua CreateMap<UserStoryCharacterMapping, UserStoryCharacterMappingDto> ở trên
        CreateMap<GeneratedStory, GeneratedStoryDetailsDto>();
    }
}
