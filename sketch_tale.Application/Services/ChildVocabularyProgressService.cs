using AutoMapper;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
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
        if (dto.VocabularyTemplateId == Guid.Empty)
        {
            throw new ArgumentException("VocabularyTemplateId không hợp lệ.");
        }

        if (dto.ListenIncrement <= 0)
        {
            throw new ArgumentException("Số lượt nghe tăng thêm phải lớn hơn 0.");
        }

        var vocabulary = await _unitOfWork.VocabularyTemplateRepository.GetByIdAsync(dto.VocabularyTemplateId);
        if (vocabulary == null)
        {
            throw new KeyNotFoundException($"Từ vựng với Id {dto.VocabularyTemplateId} không tồn tại.");
        }

        Guid childProfileId = await ResolveAndAuthorizeActiveChildAsync(dto.ChildProfileId);

        var progress = await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndVocabularyAsync(childProfileId, dto.VocabularyTemplateId);
        if (progress == null)
        {
            progress = new ChildVocabularyProgress
            {
                ChildProfileId = childProfileId,
                VocabularyTemplateId = dto.VocabularyTemplateId,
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

        progress.Vocabulary = vocabulary;
        var resultDto = await MapToProgressDtoAsync(progress);
        resultDto.Message = $"Bé đã nghe và học từ '{vocabulary.WordVi}' tổng cộng {progress.TotalListenCount} lần! 🔊";
        return resultDto;
    }

    // Đánh dấu từ vựng đã học (IsLearned = true) hoặc chưa học (IsLearned = false)
    public async Task<ChildVocabularyProgressDto> MarkLearnedAsync(MarkVocabularyLearnedDto dto)
    {
        if (dto.VocabularyTemplateId == Guid.Empty)
        {
            throw new ArgumentException("VocabularyTemplateId không hợp lệ.");
        }

        var vocabulary = await _unitOfWork.VocabularyTemplateRepository.GetByIdAsync(dto.VocabularyTemplateId);
        if (vocabulary == null)
        {
            throw new KeyNotFoundException($"Từ vựng với Id {dto.VocabularyTemplateId} không tồn tại.");
        }

        Guid childProfileId = await ResolveAndAuthorizeActiveChildAsync(dto.ChildProfileId);

        var progress = await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndVocabularyAsync(childProfileId, dto.VocabularyTemplateId);
        if (progress == null)
        {
            progress = new ChildVocabularyProgress
            {
                ChildProfileId = childProfileId,
                VocabularyTemplateId = dto.VocabularyTemplateId,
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

        progress.Vocabulary = vocabulary;
        var resultDto = await MapToProgressDtoAsync(progress);
        resultDto.Message = dto.IsLearned
            ? $"Đã đánh dấu bé đã học từ '{vocabulary.WordVi}'! 🎉"
            : $"Đã đánh dấu từ '{vocabulary.WordVi}' là chưa học.";
        return resultDto;
    }

    public async Task<ChildVocabularyProgressDto> GetProgressByVocabularyAsync(Guid childProfileId, Guid vocabularyTemplateId)
    {
        await ValidateChildAccessAsync(childProfileId);

        var vocabulary = await _unitOfWork.VocabularyTemplateRepository.GetByIdAsync(vocabularyTemplateId);
        if (vocabulary == null)
        {
            throw new KeyNotFoundException($"Từ vựng với Id {vocabularyTemplateId} không tồn tại.");
        }

        var progress = await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndVocabularyAsync(childProfileId, vocabularyTemplateId);
        if (progress == null)
        {
            var emptyProgress = new ChildVocabularyProgress
            {
                Id = Guid.Empty,
                ChildProfileId = childProfileId,
                VocabularyTemplateId = vocabularyTemplateId,
                TotalListenCount = 0,
                IsLearned = false,
                Vocabulary = vocabulary
            };
            return await MapToProgressDtoAsync(emptyProgress);
        }

        progress.Vocabulary ??= vocabulary;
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

    public async Task<IEnumerable<ChildVocabularyProgressDto>> GetProgressByChildAndStoryAsync(Guid childProfileId, Guid storyTemplateId)
    {
        await ValidateChildAccessAsync(childProfileId);

        var storyTitle = await _unitOfWork.ChildVocabularyProgressRepository.GetStoryTitleByIdAsync(storyTemplateId);
        if (storyTitle == null)
        {
            throw new KeyNotFoundException($"Truyện mẫu với Id {storyTemplateId} không tồn tại.");
        }

        var pages = (await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(storyTemplateId))
            .OrderBy(p => p.PageNumber)
            .ToList();

        var existingProgresses = (await _unitOfWork.ChildVocabularyProgressRepository.GetByChildAndStoryTemplateAsync(childProfileId, storyTemplateId))
            .ToDictionary(p => p.VocabularyTemplateId, p => p);

        var result = new List<ChildVocabularyProgressDto>();

        foreach (var page in pages)
        {
            var vocabs = await _unitOfWork.VocabularyTemplateRepository.GetVocabsByPageIdAsync(page.Id);
            foreach (var vocab in vocabs)
            {
                if (existingProgresses.TryGetValue(vocab.Id, out var progress))
                {
                    progress.Vocabulary ??= vocab;
                    result.Add(BuildProgressDto(progress, vocab, page, storyTitle));
                }
                else
                {
                    var emptyProgress = new ChildVocabularyProgress
                    {
                        Id = Guid.Empty,
                        ChildProfileId = childProfileId,
                        VocabularyTemplateId = vocab.Id,
                        TotalListenCount = 0,
                        IsLearned = false,
                        Vocabulary = vocab
                    };
                    result.Add(BuildProgressDto(emptyProgress, vocab, page, storyTitle));
                }
            }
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
            .ToDictionary(p => p.VocabularyTemplateId, p => p);

        var result = new List<ChildVocabularyProgressDto>();
        foreach (var vocab in vocabs)
        {
            if (existingProgresses.TryGetValue(vocab.Id, out var progress))
            {
                progress.Vocabulary ??= vocab;
                result.Add(BuildProgressDto(progress, vocab, page, storyTitle));
            }
            else
            {
                var emptyProgress = new ChildVocabularyProgress
                {
                    Id = Guid.Empty,
                    ChildProfileId = childProfileId,
                    VocabularyTemplateId = vocab.Id,
                    TotalListenCount = 0,
                    IsLearned = false,
                    Vocabulary = vocab
                };
                result.Add(BuildProgressDto(emptyProgress, vocab, page, storyTitle));
            }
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

    private async Task<ChildVocabularyProgressDto> MapToProgressDtoAsync(ChildVocabularyProgress progress)
    {
        var vocab = progress.Vocabulary
                    ?? await _unitOfWork.VocabularyTemplateRepository.GetByIdAsync(progress.VocabularyTemplateId);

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

        return BuildProgressDto(progress, vocab, page, storyTitle);
    }

    private ChildVocabularyProgressDto BuildProgressDto(
        ChildVocabularyProgress progress,
        VocabularyTemplate? vocab,
        StoryPageTemplate? page,
        string? storyTitle)
    {
        var dto = _mapper.Map<ChildVocabularyProgressDto>(progress);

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
