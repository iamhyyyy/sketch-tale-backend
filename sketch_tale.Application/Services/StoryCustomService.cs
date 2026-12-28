using AutoMapper;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Helpers;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services;

public class StoryCustomService : IStoryCustomService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;

    public StoryCustomService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUserService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    public async Task<IEnumerable<StoryCustomDto>> GetMyCustomStoriesAsync()
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var stories = await _unitOfWork.StoryCustomRepository.GetByParentUserIdAsync(parentId);
        return _mapper.Map<IEnumerable<StoryCustomDto>>(stories);
    }

    public async Task<IEnumerable<StoryCustomDto>> GetPublishedCustomStoriesForChildAsync(Guid childProfileId)
    {
        var child = await _unitOfWork.ChildProfileRepository.GetByIdAsync(childProfileId);
        if (child == null)
        {
            throw new KeyNotFoundException($"Hồ sơ bé với Id {childProfileId} không tồn tại.");
        }

        if (Guid.TryParse(_currentUserService.UserId, out var userId))
        {
            var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(userId);
            if (currentChild != null && currentChild.Id != childProfileId)
            {
                throw new UnauthorizedAccessException("Bé không thể xem truyện tùy chỉnh của bé khác.");
            }

            if (currentChild == null && child.ParentProfileId != userId)
            {
                throw new UnauthorizedAccessException("Bạn không có quyền xem truyện tùy chỉnh của bé này.");
            }
        }

        // Chỉ trả các truyện do chính phụ huynh của bé xuất bản (không public lên hệ thống)
        var stories = await _unitOfWork.StoryCustomRepository.GetActiveByParentUserIdAsync(child.ParentProfileId);
        return _mapper.Map<IEnumerable<StoryCustomDto>>(stories);
    }

    public async Task<StoryCustomDto?> GetByIdAsync(Guid id)
    {
        var story = await CustomStoryAccessHelper.GetReadableStoryAsync(_unitOfWork, id, _currentUserService);
        return _mapper.Map<StoryCustomDto>(story);
    }

    public async Task<StoryCustomDto> CloneFromTemplateAsync(CloneStoryTemplateToCustomDto dto)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId);

        var template = await _unitOfWork.StoryTemplateRepository.GetByIdAsync(dto.StoryTemplateId);
        if (template == null || template.Status != CommonStatus.Active)
        {
            throw new KeyNotFoundException($"Truyện mẫu với Id {dto.StoryTemplateId} không tồn tại hoặc chưa được xuất bản.");
        }

        var now = DateTime.UtcNow.AddHours(7);

        var storyCustom = new StoryCustom
        {
            Id = Guid.NewGuid(),
            EducationThemeId = template.EducationThemeId,
            Title = string.IsNullOrWhiteSpace(dto.Title) ? template.Title : dto.Title.Trim(),
            Description = dto.Description ?? template.Description,
            AgeGroup = template.AgeGroup,
            CoverImageUrl = template.CoverImageUrl,
            TotalPageNumbers = template.TotalPageNumbers,
            Status = CommonStatus.Draft,
            CreatedAt = now,
            CreateBy = parentId
        };
        await _unitOfWork.StoryCustomRepository.AddAsync(storyCustom);

        // 1. Clone Roles
        var templateRoles = (await _unitOfWork.StoryRoleTemplateRepository.GetRolesByStoryIdAsync(template.Id)).ToList();
        var roleIdMap = new Dictionary<Guid, Guid>();
        foreach (var role in templateRoles)
        {
            var newRoleId = Guid.NewGuid();
            roleIdMap[role.Id] = newRoleId;
            await _unitOfWork.StoryRoleCustomRepository.AddAsync(new StoryRoleCustom
            {
                Id = newRoleId,
                StoryCustomId = storyCustom.Id,
                StoryRoleType = role.StoryRoleType,
                RoleName = role.RoleName,
                Description = role.Description,
                AllowCustomCharacter = role.AllowCustomCharacter,
                Category = role.Category,
                CanFly = role.CanFly,
                CanSwim = role.CanSwim,
                RequiresParentApproval = role.RequiresParentApproval,
                DefaultAssetUrl = role.DefaultAssetUrl,
                Status = role.Status,
                CreatedAt = now,
                CreateBy = parentId
            });
        }

        // 2. Clone Pages
        var templatePages = (await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(template.Id)).ToList();
        var pageIdMap = new Dictionary<Guid, Guid>();
        foreach (var page in templatePages)
        {
            var newPageId = Guid.NewGuid();
            pageIdMap[page.Id] = newPageId;
            await _unitOfWork.StoryPageCustomRepository.AddAsync(new StoryPageCustom
            {
                Id = newPageId,
                StoryCustomId = storyCustom.Id,
                PageNumber = page.PageNumber,
                RawText = page.RawText,
                BackgroundUrl = page.BackgroundUrl,
                AudioNarrationUrl = page.AudioNarrationUrl,
                CompositionJson = page.CompositionJson,
                IsStartPage = page.IsStartPage,
                IsEndingPage = page.IsEndingPage,
                ChoicePromptText = page.ChoicePromptText,
                ChoicePromptAudioUrl = page.ChoicePromptAudioUrl,
                Status = page.Status,
                CreatedAt = now,
                CreateBy = parentId
            });

            // Clone Slots per Page
            var slots = await _unitOfWork.CharacterSlotTemplateRepository.GetSlotsByPageIdAsync(page.Id);
            foreach (var slot in slots)
            {
                if (!roleIdMap.TryGetValue(slot.StoryRoleTemplateId, out var mappedRoleId)) continue;
                await _unitOfWork.CharacterSlotCustomRepository.AddAsync(new CharacterSlotCustom
                {
                    Id = Guid.NewGuid(),
                    StoryPageCustomId = newPageId,
                    StoryRoleCustomId = mappedRoleId,
                    PosX = slot.PosX,
                    PosY = slot.PosY,
                    Scale = slot.Scale,
                    FlipHorizontal = slot.FlipHorizontal,
                    Status = slot.Status,
                    CreatedAt = now,
                    CreateBy = parentId
                });
            }

            // Clone Vocabularies per Page
            var vocabs = await _unitOfWork.VocabularyTemplateRepository.GetVocabsByPageIdAsync(page.Id);
            foreach (var vocab in vocabs)
            {
                await _unitOfWork.VocabularyCustomRepository.AddAsync(new VocabularyCustom
                {
                    Id = Guid.NewGuid(),
                    StoryPageCustomId = newPageId,
                    WordVi = vocab.WordVi,
                    WordEn = vocab.WordEn,
                    Meaning = vocab.Meaning,
                    IPA = vocab.IPA,
                    AudioUrlVi = vocab.AudioUrlVi,
                    AudioUrlEn = vocab.AudioUrlEn,
                    CreatedAt = now,
                    CreateBy = parentId
                });
            }

            // Clone Quizzes per Page
            var quizzes = await _unitOfWork.StoryQuizTemplateRepository.GetQuizzesByPageIdAsync(page.Id);
            foreach (var quiz in quizzes)
            {
                await _unitOfWork.StoryQuizCustomRepository.AddAsync(new StoryQuizCustom
                {
                    Id = Guid.NewGuid(),
                    StoryPageCustomId = newPageId,
                    QuestionText = quiz.QuestionText,
                    QuestionAudioUrl = quiz.QuestionAudioUrl,
                    QuestionPicUrl = quiz.QuestionPicUrl,
                    OptionsJson = quiz.OptionsJson,
                    CorrectOptionIndex = quiz.CorrectOptionIndex,
                    Status = quiz.Status,
                    CreatedAt = now,
                    CreateBy = parentId
                });
            }
        }

        // 3. Clone Choices (remap SourcePageId & TargetPageId)
        var templateChoices = await _unitOfWork.StoryPageChoiceTemplateRepository.GetByStoryIdAsync(template.Id);
        foreach (var choice in templateChoices)
        {
            if (!pageIdMap.TryGetValue(choice.SourcePageId, out var newSourceId) ||
                !pageIdMap.TryGetValue(choice.TargetPageId, out var newTargetId))
            {
                continue;
            }

            await _unitOfWork.StoryPageChoiceCustomRepository.AddAsync(new StoryPageChoiceCustom
            {
                Id = Guid.NewGuid(),
                SourcePageId = newSourceId,
                TargetPageId = newTargetId,
                ChoiceText = choice.ChoiceText,
                ChoiceAudioUrl = choice.ChoiceAudioUrl,
                ChoiceIconUrl = choice.ChoiceIconUrl,
                DisplayOrder = choice.DisplayOrder,
                RequiredCanFly = choice.RequiredCanFly,
                RequiredCanSwim = choice.RequiredCanSwim,
                CreatedAt = now,
                CreateBy = parentId
            });
        }

        await _unitOfWork.CompleteAsync();
        return _mapper.Map<StoryCustomDto>(storyCustom);
    }

    public async Task<bool> UpdateAsync(Guid id, UpdateStoryCustomDto dto)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, id, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        story.EducationThemeId = dto.EducationThemeId;
        story.Title = dto.Title;
        story.Description = dto.Description;
        if (!string.IsNullOrWhiteSpace(dto.CoverImageUrl))
        {
            story.CoverImageUrl = dto.CoverImageUrl;
        }
        story.AgeGroup = dto.AgeGroup;
        story.UpdatedAt = DateTime.UtcNow.AddHours(7);
        story.UpdateBy = parentId;

        _unitOfWork.StoryCustomRepository.Update(story);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, id, parentId);

        story.Status = CommonStatus.Inactive;
        story.UpdatedAt = DateTime.UtcNow.AddHours(7);
        story.UpdateBy = parentId;

        _unitOfWork.StoryCustomRepository.Update(story);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<StoryCustomDto> PublishAsync(Guid id, PublishStoryCustomDto dto)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, id, parentId);

        if (!dto.AcceptResponsibility)
        {
            throw new InvalidOperationException("Phụ huynh phải xác nhận chịu trách nhiệm toàn bộ nội dung trước khi xuất bản cho bé.");
        }

        var activePages = (await _unitOfWork.StoryPageCustomRepository.GetPagesByStoryIdAsync(story.Id)).ToList();
        var choices = (await _unitOfWork.StoryPageChoiceCustomRepository.GetChoicesByStoryIdAsync(story.Id)).ToList();

        var graphErrors = StoryGraphValidator.Validate(activePages, choices);
        if (graphErrors.Count > 0)
        {
            throw new InvalidOperationException($"Cấu trúc trang truyện tùy chỉnh chưa hợp lệ: {string.Join(" | ", graphErrors)}");
        }

        // Nếu Parent có chỉnh sửa bất kỳ mục nào sau khi clone, bắt buộc phải đi qua bước confirm đầy đủ
        // (StoryPages, Choices, Vocabulary, Quiz). Khi đã confirm, mọi sự bất hợp lý do Parent tự chịu trách nhiệm.
        var allRoles = (await _unitOfWork.StoryRoleCustomRepository.GetAllRolesByStoryIdAsync(story.Id)).ToList();
        var allPages = (await _unitOfWork.StoryPageCustomRepository.GetAllPagesByStoryIdAsync(story.Id)).ToList();
        var allQuizzes = (await _unitOfWork.StoryQuizCustomRepository.GetAllQuizzesByStoryIdAsync(story.Id)).ToList();
        var allVocabs = (await _unitOfWork.VocabularyCustomRepository.GetVocabsByStoryIdAsync(story.Id)).ToList();

        bool hasAnyModification =
            story.UpdatedAt.HasValue ||
            allRoles.Any(r => r.UpdatedAt.HasValue) ||
            allPages.Any(p => p.UpdatedAt.HasValue) ||
            choices.Any(c => c.UpdatedAt.HasValue) ||
            allVocabs.Any(v => v.UpdatedAt.HasValue) ||
            allQuizzes.Any(q => q.UpdatedAt.HasValue);

        if (hasAnyModification &&
            (!dto.ConfirmStoryPages || !dto.ConfirmChoices || !dto.ConfirmVocabulary || !dto.ConfirmQuiz))
        {
            throw new InvalidOperationException(
                "Bạn đã chỉnh sửa nội dung truyện nên bắt buộc phải xác nhận đầy đủ các bước: Trang truyện (ConfirmStoryPages), Lựa chọn nhánh (ConfirmChoices), Từ vựng (ConfirmVocabulary) và Câu hỏi (ConfirmQuiz) trước khi xuất bản.");
        }

        // Thu phí credit khi Parent xuất bản bản truyện tùy chỉnh cho con của mình (chỉ thu 1 lần duy nhất cho mỗi StoryCustom)
        bool alreadyCharged = story.Status == CommonStatus.Active ||
            await _unitOfWork.CreditTransactionLogRepository.HasCustomStoryChargeAsync(parentId, story.Id);

        if (!alreadyCharged)
        {
            var parentProfile = await _unitOfWork.ParentProfileRepository.GetByIdAsync(parentId);
            if (parentProfile == null)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ phụ huynh để trừ phí credit.");
            }

            var customStoryCost = await _unitOfWork.CreditCostRepository.GetCostByFeatureKeyAsync("CustomStory", 100);
            if (parentProfile.RemainingMonthlyCredit < customStoryCost)
            {
                throw new InvalidOperationException(
                    $"Số dư credit không đủ ({parentProfile.RemainingMonthlyCredit} < {customStoryCost}) để xuất bản truyện tùy chỉnh cho bé.");
            }

            var creditBefore = parentProfile.RemainingMonthlyCredit;
            parentProfile.RemainingMonthlyCredit -= customStoryCost;
            parentProfile.UpdatedAt = DateTime.UtcNow.AddHours(7);
            _unitOfWork.ParentProfileRepository.Update(parentProfile);

            await _unitOfWork.CreditTransactionLogRepository.AddAsync(new CreditTransactionLog
            {
                Id = Guid.NewGuid(),
                ParentProfileId = parentProfile.Id,
                ActionType = ActionType.Spend,
                FeatureKey = "CustomStory",
                Amount = customStoryCost,
                CreditBefore = creditBefore,
                CreditAfter = parentProfile.RemainingMonthlyCredit,
                Description = $"Xuất bản truyện tùy chỉnh cho bé (StoryCustomId: {story.Id})",
                CreatedAt = DateTime.UtcNow.AddHours(7),
                CreateBy = parentId
            });
        }

        story.Status = CommonStatus.Active;
        story.TotalPageNumbers = activePages.Count;
        story.UpdatedAt = DateTime.UtcNow.AddHours(7);
        story.UpdateBy = parentId;

        _unitOfWork.StoryCustomRepository.Update(story);
        await _unitOfWork.CompleteAsync();

        return _mapper.Map<StoryCustomDto>(story);
    }

    public async Task<bool> UnpublishAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, id, parentId);

        story.Status = CommonStatus.Draft;
        story.UpdatedAt = DateTime.UtcNow.AddHours(7);
        story.UpdateBy = parentId;

        _unitOfWork.StoryCustomRepository.Update(story);
        await _unitOfWork.CompleteAsync();
        return true;
    }
}
