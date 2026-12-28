using AutoMapper;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services;

public class ChildVocabularyProgressService : IChildVocabularyProgressService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;

    public ChildVocabularyProgressService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUserService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    // Ghi nhận bé nhấn nghe phát âm từ vựng (tự tăng lượt nghe & đánh dấu đã học)
    public async Task<ChildVocabularyProgressDto> RecordListenAsync(RecordVocabularyListenDto dto)
    {
        var requestedVocabId = dto.VocabularyCustomId.HasValue && dto.VocabularyCustomId != Guid.Empty
            ? dto.VocabularyCustomId.Value
            : dto.VocabularyTemplateId;

        if (requestedVocabId == Guid.Empty)
        {
            throw new ArgumentException("VocabularyTemplateId hoặc VocabularyCustomId không hợp lệ.");
        }

        if (dto.ListenIncrement <= 0)
        {
            throw new ArgumentException("Số lượt nghe tăng thêm phải lớn hơn 0.");
        }

        var (templateVocab, customVocab) = await ResolveVocabularyAsync(requestedVocabId, dto.VocabularyCustomId.HasValue);
        if (templateVocab == null && customVocab == null)
        {
            throw new KeyNotFoundException($"Từ vựng với Id {requestedVocabId} không tồn tại.");
        }

        bool isCustom = customVocab != null;
        Guid childProfileId = await ResolveAndAuthorizeActiveChildAsync(dto.ChildProfileId);

        var progress = isCustom
            ? await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndCustomVocabularyAsync(childProfileId, requestedVocabId)
            : await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndVocabularyAsync(childProfileId, requestedVocabId);

        if (progress == null)
        {
            progress = new ChildVocabularyProgress
            {
                ChildProfileId = childProfileId,
                VocabularyTemplateId = isCustom ? null : requestedVocabId,
                VocabularyCustomId = isCustom ? requestedVocabId : null,
                TotalListenCount = dto.ListenIncrement,
                IsLearned = true
            };

            await _unitOfWork.ChildVocabularyProgressRepository.AddAsync(progress);
        }
        else
        {
            progress.TotalListenCount += dto.ListenIncrement;
            progress.IsLearned = true;
            _unitOfWork.ChildVocabularyProgressRepository.Update(progress);
        }

        await _unitOfWork.CompleteAsync();

        progress.VocabularyTemplate = templateVocab;
        progress.VocabularyCustom = customVocab;
        var wordVi = isCustom ? customVocab!.WordVi : templateVocab!.WordVi;
        var resultDto = await MapToProgressDtoAsync(progress);
        resultDto.Message = $"Bé đã nghe và học từ '{wordVi}' tổng cộng {progress.TotalListenCount} lần! 🔊";
        return resultDto;
    }

    // Đánh dấu từ vựng đã học (IsLearned = true) hoặc chưa học (IsLearned = false)
    public async Task<ChildVocabularyProgressDto> MarkLearnedAsync(MarkVocabularyLearnedDto dto)
    {
        var requestedVocabId = dto.VocabularyCustomId.HasValue && dto.VocabularyCustomId != Guid.Empty
            ? dto.VocabularyCustomId.Value
            : dto.VocabularyTemplateId;

        if (requestedVocabId == Guid.Empty)
        {
            throw new ArgumentException("VocabularyTemplateId hoặc VocabularyCustomId không hợp lệ.");
        }

        var (templateVocab, customVocab) = await ResolveVocabularyAsync(requestedVocabId, dto.VocabularyCustomId.HasValue);
        if (templateVocab == null && customVocab == null)
        {
            throw new KeyNotFoundException($"Từ vựng với Id {requestedVocabId} không tồn tại.");
        }

        bool isCustom = customVocab != null;
        Guid childProfileId = await ResolveAndAuthorizeActiveChildAsync(dto.ChildProfileId);

        var progress = isCustom
            ? await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndCustomVocabularyAsync(childProfileId, requestedVocabId)
            : await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndVocabularyAsync(childProfileId, requestedVocabId);

        if (progress == null)
        {
            progress = new ChildVocabularyProgress
            {
                ChildProfileId = childProfileId,
                VocabularyTemplateId = isCustom ? null : requestedVocabId,
                VocabularyCustomId = isCustom ? requestedVocabId : null,
                TotalListenCount = 0,
                IsLearned = dto.IsLearned
            };

            await _unitOfWork.ChildVocabularyProgressRepository.AddAsync(progress);
        }
        else
        {
            progress.IsLearned = dto.IsLearned;
            _unitOfWork.ChildVocabularyProgressRepository.Update(progress);
        }

        await _unitOfWork.CompleteAsync();

        progress.VocabularyTemplate = templateVocab;
        progress.VocabularyCustom = customVocab;
        var wordVi = isCustom ? customVocab!.WordVi : templateVocab!.WordVi;
        var resultDto = await MapToProgressDtoAsync(progress);
        resultDto.Message = dto.IsLearned
            ? $"Đã đánh dấu bé đã học từ '{wordVi}'! 🎉"
            : $"Đã đánh dấu từ '{wordVi}' là chưa học.";
        return resultDto;
    }

    public async Task<ChildVocabularyProgressDto> GetProgressByVocabularyAsync(Guid childProfileId, Guid vocabularyTemplateId)
    {
        await ValidateChildAccessAsync(childProfileId);

        var (templateVocab, customVocab) = await ResolveVocabularyAsync(vocabularyTemplateId, forceCustom: false);
        if (templateVocab == null && customVocab == null)
        {
            throw new KeyNotFoundException($"Từ vựng với Id {vocabularyTemplateId} không tồn tại.");
        }

        bool isCustom = customVocab != null;
        var progress = isCustom
            ? await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndCustomVocabularyAsync(childProfileId, vocabularyTemplateId)
            : await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndVocabularyAsync(childProfileId, vocabularyTemplateId);

        if (progress == null)
        {
            var emptyProgress = new ChildVocabularyProgress
            {
                ChildProfileId = childProfileId,
                VocabularyTemplateId = isCustom ? null : vocabularyTemplateId,
                VocabularyCustomId = isCustom ? vocabularyTemplateId : null,
                TotalListenCount = 0,
                IsLearned = false,
                VocabularyTemplate = templateVocab,
                VocabularyCustom = customVocab
            };
            return await MapToProgressDtoAsync(emptyProgress);
        }

        progress.VocabularyTemplate ??= templateVocab;
        progress.VocabularyCustom ??= customVocab;
        return await MapToProgressDtoAsync(progress);
    }

    public async Task<ChildVocabularySummaryDto> GetProgressByChildIdAsync(Guid childProfileId)
    {
        var childProfile = await ValidateChildAccessAsync(childProfileId);

        var progressList = (await _unitOfWork.ChildVocabularyProgressRepository.GetByChildProfileIdAsync(childProfileId)).ToList();

        var dtos = new List<ChildVocabularyProgressDto>();
        foreach (var item in progressList)
        {
            dtos.Add(await MapToProgressDtoAsync(item));
        }

        int totalTracked = dtos.Count;
        int totalLearned = dtos.Count(d => d.IsLearned);
        int totalUnlearned = totalTracked - totalLearned;
        int totalListens = dtos.Sum(d => d.TotalListenCount);

        return new ChildVocabularySummaryDto
        {
            ChildProfileId = childProfileId,
            ChildNickName = childProfile.NickName,
            TotalVocabulariesTracked = totalTracked,
            TotalLearnedVocabularies = totalLearned,
            TotalUnlearnedVocabularies = totalUnlearned,
            TotalListenCount = totalListens,
            Vocabularies = dtos
        };
    }

    public async Task<IEnumerable<ChildVocabularyProgressDto>> GetProgressByChildAndStoryAsync(
        Guid childProfileId,
        Guid storyTemplateId,
        List<Guid>? visitedPageIds = null)
    {
        await ValidateChildAccessAsync(childProfileId);

        var storyTitle = await _unitOfWork.ChildVocabularyProgressRepository.GetStoryTitleByIdAsync(storyTemplateId);
        if (storyTitle == null)
        {
            throw new KeyNotFoundException($"Truyện mẫu với Id {storyTemplateId} không tồn tại.");
        }

        var activePages = (await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(storyTemplateId))
            .Where(p => p.Status != CommonStatus.Inactive)
            .ToList();

        List<StoryPageTemplate> targetPages;
        var distinctVisitedIds = (visitedPageIds ?? new List<Guid>())
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (distinctVisitedIds.Count > 0)
        {
            var activePagesById = activePages.ToDictionary(p => p.Id);
            targetPages = distinctVisitedIds
                .Where(id => activePagesById.ContainsKey(id))
                .Select(id => activePagesById[id])
                .ToList();
        }
        else
        {
            targetPages = activePages.OrderBy(p => p.PageNumber).ToList();
        }

        var existingProgresses = (await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndStoryTemplateAsync(childProfileId, storyTemplateId))
            .Where(p => p.VocabularyTemplateId.HasValue)
            .ToDictionary(p => p.VocabularyTemplateId!.Value, p => p);

        var result = new List<ChildVocabularyProgressDto>();

        foreach (var page in targetPages)
        {
            var vocabs = await _unitOfWork.VocabularyTemplateRepository.GetVocabsByPageIdAsync(page.Id);
            AppendPageVocabularies(result, childProfileId, vocabs, existingProgresses, page, storyTitle);
        }

        return result;
    }

    public async Task<IEnumerable<ChildVocabularyProgressDto>> GetProgressByChildAndPageAsync(Guid childProfileId, Guid storyPageTemplateId)
    {
        await ValidateChildAccessAsync(childProfileId);

        var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(storyPageTemplateId);
        if (page == null)
        {
            throw new KeyNotFoundException($"Trang truyện với Id {storyPageTemplateId} không tồn tại.");
        }

        var storyTitle = await _unitOfWork.ChildVocabularyProgressRepository.GetStoryTitleByIdAsync(page.StoryTemplateId);
        var vocabs = await _unitOfWork.VocabularyTemplateRepository.GetVocabsByPageIdAsync(storyPageTemplateId);
        var existingProgresses = (await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndPageAsync(childProfileId, storyPageTemplateId))
            .Where(p => p.VocabularyTemplateId.HasValue)
            .ToDictionary(p => p.VocabularyTemplateId!.Value, p => p);

        var result = new List<ChildVocabularyProgressDto>();
        AppendPageVocabularies(result, childProfileId, vocabs, existingProgresses, page, storyTitle);

        return result;
    }

    public async Task<IEnumerable<ChildVocabularyProgressDto>> GetProgressByChildAndVisitedPagesAsync(
        Guid childProfileId,
        GenerateReadingVocabRequestDto dto)
    {
        await ValidateChildAccessAsync(childProfileId);

        var distinctPageIds = (dto?.VisitedPageIds ?? new List<Guid>())
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (distinctPageIds.Count == 0)
        {
            throw new ArgumentException("Danh sách trang đã đọc (VisitedPageIds) không được để trống.");
        }

        var allProgresses = (await _unitOfWork.ChildVocabularyProgressRepository.GetByChildProfileIdAsync(childProfileId)).ToList();
        var existingTemplateProgresses = allProgresses
            .Where(p => p.VocabularyTemplateId.HasValue)
            .ToDictionary(p => p.VocabularyTemplateId!.Value, p => p);
        var existingCustomProgresses = allProgresses
            .Where(p => p.VocabularyCustomId.HasValue)
            .ToDictionary(p => p.VocabularyCustomId!.Value, p => p);

        var storyTitlesByStoryId = new Dictionary<Guid, string?>();
        var result = new List<ChildVocabularyProgressDto>();

        foreach (var pageId in distinctPageIds)
        {
            var templatePage = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(pageId);
            if (templatePage != null)
            {
                if (templatePage.Status == CommonStatus.Inactive) continue;

                if (!storyTitlesByStoryId.TryGetValue(templatePage.StoryTemplateId, out var storyTitle))
                {
                    storyTitle = await _unitOfWork.ChildVocabularyProgressRepository.GetStoryTitleByIdAsync(templatePage.StoryTemplateId);
                    storyTitlesByStoryId[templatePage.StoryTemplateId] = storyTitle;
                }

                var vocabs = await _unitOfWork.VocabularyTemplateRepository.GetVocabsByPageIdAsync(pageId);
                AppendPageVocabularies(result, childProfileId, vocabs, existingTemplateProgresses, templatePage, storyTitle);
                continue;
            }

            var customPage = await _unitOfWork.StoryPageCustomRepository.GetByIdAsync(pageId);
            if (customPage == null || customPage.Status == CommonStatus.Inactive)
            {
                continue;
            }

            if (!storyTitlesByStoryId.TryGetValue(customPage.StoryCustomId, out var customStoryTitle))
            {
                var customStory = await _unitOfWork.StoryCustomRepository.GetByIdAsync(customPage.StoryCustomId);
                customStoryTitle = customStory?.Title;
                storyTitlesByStoryId[customPage.StoryCustomId] = customStoryTitle;
            }

            var customVocabs = await _unitOfWork.VocabularyCustomRepository.GetVocabsByPageIdAsync(pageId);
            AppendCustomPageVocabularies(result, childProfileId, customVocabs, existingCustomProgresses, customPage, customStoryTitle);
        }

        return result;
    }

    public async Task<ChildVocabularyProgressDto> ResetVocabularyProgressAsync(Guid progressId)
    {
        var progress = await _unitOfWork.ChildVocabularyProgressRepository.GetByIdAsync(progressId);
        if (progress == null)
        {
            throw new KeyNotFoundException($"Tiến độ từ vựng với Id {progressId} không tồn tại.");
        }

        await ValidateChildAccessAsync(progress.ChildProfileId);

        progress.TotalListenCount = 0;
        progress.IsLearned = false;

        _unitOfWork.ChildVocabularyProgressRepository.Update(progress);
        await _unitOfWork.CompleteAsync();

        var dto = await MapToProgressDtoAsync(progress);
        dto.Message = "Đã đặt lại tiến độ từ vựng về trạng thái chưa học.";
        return dto;
    }

    private async Task<Guid> ResolveAndAuthorizeActiveChildAsync(Guid? dtoChildProfileId)
    {
        Guid childProfileId = Guid.Empty;

        if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
        {
            var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(loggedInUserId);
            if (currentChild != null)
            {
                if (dtoChildProfileId.HasValue && dtoChildProfileId.Value != Guid.Empty && dtoChildProfileId.Value != currentChild.Id)
                {
                    throw new UnauthorizedAccessException("Bé chỉ có thể cập nhật tiến độ từ vựng của chính mình!");
                }
                childProfileId = currentChild.Id;
            }
        }

        if (childProfileId == Guid.Empty)
        {
            if (!dtoChildProfileId.HasValue || dtoChildProfileId.Value == Guid.Empty)
            {
                throw new ArgumentException("Không xác định được hồ sơ bé (ChildProfileId).");
            }

            var childProfile = await ValidateChildAccessAsync(dtoChildProfileId.Value);
            childProfileId = childProfile.Id;
        }

        return childProfileId;
    }

    private async Task<ChildProfile> ValidateChildAccessAsync(Guid childProfileId)
    {
        var childProfile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(childProfileId);
        if (childProfile == null)
        {
            throw new KeyNotFoundException($"Hồ sơ bé với Id {childProfileId} không tồn tại.");
        }

        if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
        {
            var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(loggedInUserId);
            if (currentChild != null)
            {
                if (currentChild.Id != childProfileId)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền truy cập tiến độ học từ vựng của bé khác!");
                }
            }
            else
            {
                var parentProfile = await _unitOfWork.ParentProfileRepository.GetByIdAsync(loggedInUserId);
                if (parentProfile != null && childProfile.ParentProfileId != loggedInUserId)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền truy cập tiến độ học từ vựng của bé này!");
                }
            }
        }

        return childProfile;
    }

    private async Task<(VocabularyTemplate? Template, VocabularyCustom? Custom)> ResolveVocabularyAsync(
        Guid vocabId,
        bool forceCustom)
    {
        if (forceCustom)
        {
            return (null, await _unitOfWork.VocabularyCustomRepository.GetByIdAsync(vocabId));
        }

        var template = await _unitOfWork.VocabularyTemplateRepository.GetByIdAsync(vocabId);
        if (template != null)
        {
            return (template, null);
        }

        return (null, await _unitOfWork.VocabularyCustomRepository.GetByIdAsync(vocabId));
    }

    private void AppendCustomPageVocabularies(
        List<ChildVocabularyProgressDto> result,
        Guid childProfileId,
        IEnumerable<VocabularyCustom> vocabs,
        Dictionary<Guid, ChildVocabularyProgress> existingProgresses,
        StoryPageCustom page,
        string? storyTitle)
    {
        foreach (var vocab in vocabs)
        {
            if (existingProgresses.TryGetValue(vocab.Id, out var progress))
            {
                progress.VocabularyCustom ??= vocab;
                var dto = BuildProgressDto(progress, null, null, storyTitle);
                dto.PageNumber = page.PageNumber;
                dto.StoryTemplateId = page.StoryCustomId;
                result.Add(dto);
            }
            else
            {
                var emptyProgress = new ChildVocabularyProgress
                {
                    ChildProfileId = childProfileId,
                    VocabularyCustomId = vocab.Id,
                    TotalListenCount = 0,
                    IsLearned = false,
                    VocabularyCustom = vocab
                };
                var dto = BuildProgressDto(emptyProgress, null, null, storyTitle);
                dto.PageNumber = page.PageNumber;
                dto.StoryTemplateId = page.StoryCustomId;
                result.Add(dto);
            }
        }
    }

    private async Task<ChildVocabularyProgressDto> MapToProgressDtoAsync(ChildVocabularyProgress progress)
    {
        var vocabId = ResolveVocabularyId(progress);
        var vocab = progress.VocabularyTemplate;
        var customVocab = progress.VocabularyCustom;

        if (vocab == null && customVocab == null && vocabId != Guid.Empty)
        {
            if (progress.IsCustomVocabulary)
            {
                customVocab = await _unitOfWork.VocabularyCustomRepository.GetByIdAsync(vocabId);
                progress.VocabularyCustom = customVocab;
            }
            else
            {
                vocab = await _unitOfWork.VocabularyTemplateRepository.GetByIdAsync(vocabId);
                progress.VocabularyTemplate = vocab;
            }
        }

        StoryPageTemplate? page = null;
        string? storyTitle = null;

        if (vocab != null && vocab.StoryPageTemplateId != Guid.Empty)
        {
            page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(vocab.StoryPageTemplateId);
            if (page != null)
            {
                storyTitle = await _unitOfWork.ChildVocabularyProgressRepository.GetStoryTitleByIdAsync(page.StoryTemplateId);
            }
        }
        else if (customVocab != null && customVocab.StoryPageCustomId != Guid.Empty)
        {
            var customPage = await _unitOfWork.StoryPageCustomRepository.GetByIdAsync(customVocab.StoryPageCustomId);
            if (customPage != null)
            {
                var customStory = await _unitOfWork.StoryCustomRepository.GetByIdAsync(customPage.StoryCustomId);
                var dto = BuildProgressDto(progress, null, null, customStory?.Title);
                dto.PageNumber = customPage.PageNumber;
                dto.StoryTemplateId = customPage.StoryCustomId;
                return dto;
            }
        }

        return BuildProgressDto(progress, vocab, page, storyTitle);
    }

    private void AppendPageVocabularies(
        List<ChildVocabularyProgressDto> result,
        Guid childProfileId,
        IEnumerable<VocabularyTemplate> vocabs,
        Dictionary<Guid, ChildVocabularyProgress> existingProgresses,
        StoryPageTemplate page,
        string? storyTitle)
    {
        foreach (var vocab in vocabs)
        {
            if (existingProgresses.TryGetValue(vocab.Id, out var progress))
            {
                progress.VocabularyTemplate ??= vocab;
                result.Add(BuildProgressDto(progress, vocab, page, storyTitle));
            }
            else
            {
                var emptyProgress = new ChildVocabularyProgress
                {
                    ChildProfileId = childProfileId,
                    VocabularyTemplateId = vocab.Id,
                    TotalListenCount = 0,
                    IsLearned = false,
                    VocabularyTemplate = vocab
                };
                result.Add(BuildProgressDto(emptyProgress, vocab, page, storyTitle));
            }
        }
    }

    private static Guid ResolveVocabularyId(ChildVocabularyProgress progress)
    {
        return progress.VocabularyTemplateId ?? progress.VocabularyCustomId ?? Guid.Empty;
    }

    private ChildVocabularyProgressDto BuildProgressDto(
        ChildVocabularyProgress progress,
        VocabularyTemplate? vocab,
        StoryPageTemplate? page,
        string? storyTitle)
    {
        var dto = _mapper.Map<ChildVocabularyProgressDto>(progress);
        dto.VocabularyTemplateId = ResolveVocabularyId(progress);

        if (vocab != null)
        {
            dto.StoryPageTemplateId = vocab.StoryPageTemplateId;
            dto.WordVi = vocab.WordVi;
            dto.WordEn = vocab.WordEn;
            dto.Meaning = vocab.Meaning;
            dto.IPA = vocab.IPA;
            dto.AudioUrlVi = vocab.AudioUrlVi;
            dto.AudioUrlEn = vocab.AudioUrlEn;
        }
        else if (progress.VocabularyCustom != null)
        {
            dto.StoryPageTemplateId = progress.VocabularyCustom.StoryPageCustomId;
            dto.WordVi = progress.VocabularyCustom.WordVi;
            dto.WordEn = progress.VocabularyCustom.WordEn;
            dto.Meaning = progress.VocabularyCustom.Meaning;
            dto.IPA = progress.VocabularyCustom.IPA;
            dto.AudioUrlVi = progress.VocabularyCustom.AudioUrlVi;
            dto.AudioUrlEn = progress.VocabularyCustom.AudioUrlEn;
        }

        if (page != null)
        {
            dto.PageNumber = page.PageNumber;
            dto.StoryTemplateId = page.StoryTemplateId;
        }

        if (!string.IsNullOrEmpty(storyTitle))
        {
            dto.StoryTitle = storyTitle;
        }

        return dto;
    }
}
