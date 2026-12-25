using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Helpers;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;

namespace sketch_tale.Application.Services;

public class StoryPageChoiceTemplateService : IStoryPageChoiceTemplateService
{
    private const int MaxChoicesPerPage = 3;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAzureTtsService? _ttsService;
    private readonly ILogger<StoryPageChoiceTemplateService>? _logger;

    public StoryPageChoiceTemplateService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICloudinaryService cloudinaryService,
        ICurrentUserService currentUserService,
        IAzureTtsService? ttsService = null,
        ILogger<StoryPageChoiceTemplateService>? logger = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cloudinaryService = cloudinaryService;
        _currentUserService = currentUserService;
        _ttsService = ttsService;
        _logger = logger;
    }

    public async Task<IEnumerable<StoryPageChoiceTemplateDto>> GetChoicesByPageAsync(Guid pageId)
    {
        var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(pageId);
        if (page == null || page.Status == CommonStatus.Inactive)
        {
            throw new KeyNotFoundException($"Trang truyện với Id {pageId} không tồn tại.");
        }

        var choices = await _unitOfWork.StoryPageChoiceTemplateRepository.GetBySourcePageIdAsync(pageId);
        return _mapper.Map<IEnumerable<StoryPageChoiceTemplateDto>>(choices);
    }

    public async Task<StoryPageChoiceTemplateDto?> GetChoiceByIdAsync(Guid choiceId)
    {
        var choice = await _unitOfWork.StoryPageChoiceTemplateRepository.GetByIdWithPagesAsync(choiceId);
        if (choice == null) return null;

        if (choice.SourcePage.Status == CommonStatus.Inactive || choice.TargetPage.Status == CommonStatus.Inactive)
            return null;

        return _mapper.Map<StoryPageChoiceTemplateDto>(choice);
    }

    public async Task<StoryPageChoiceTemplateDto> CreateChoiceAsync(
        Guid sourcePageId,
        CreateStoryPageChoiceTemplateDto dto,
        IFormFile? audioFile = null,
        IFormFile? iconFile = null)
    {
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

        if (string.IsNullOrWhiteSpace(dto.ChoiceText))
            throw new ArgumentException("Nội dung lựa chọn (ChoiceText) không được để trống.");

        await ContentSafetyHelper.EnsureNoRestrictedKeywordsAsync(
            _unitOfWork,
            ("Nội dung lựa chọn (ChoiceText)", dto.ChoiceText));

        if (dto.TargetPageId == Guid.Empty)
            throw new ArgumentException("TargetPageId không hợp lệ.");

        if (sourcePageId == dto.TargetPageId)
            throw new InvalidOperationException("Trang nguồn và trang đích không được trùng nhau.");

        var sourcePage = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(sourcePageId);
        if (sourcePage == null || sourcePage.Status == CommonStatus.Inactive)
            throw new KeyNotFoundException($"Trang nguồn với Id {sourcePageId} không tồn tại.");

        if (sourcePage.IsEndingPage)
            throw new InvalidOperationException("Trang kết thúc không thể tạo lựa chọn đi tiếp.");

        var targetPage = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(dto.TargetPageId);
        if (targetPage == null || targetPage.Status == CommonStatus.Inactive)
            throw new KeyNotFoundException($"Trang đích với Id {dto.TargetPageId} không tồn tại.");

        if (sourcePage.StoryTemplateId != targetPage.StoryTemplateId)
            throw new InvalidOperationException("Trang nguồn và trang đích phải thuộc cùng một Story Template.");

        await EnsureStoryNotPublishedAsync(sourcePage.StoryTemplateId, "thêm lựa chọn mới");

        var existingChoices = (await _unitOfWork.StoryPageChoiceTemplateRepository.GetBySourcePageIdAsync(sourcePageId)).ToList();
        if (existingChoices.Count >= MaxChoicesPerPage)
            throw new InvalidOperationException($"Mỗi trang chỉ được tạo tối đa {MaxChoicesPerPage} lựa chọn.");

        if (existingChoices.Any(c => c.TargetPageId == dto.TargetPageId))
            throw new InvalidOperationException("Trang nguồn đã có lựa chọn dẫn đến trang đích này rồi.");

        int displayOrder;
        if (dto.DisplayOrder.HasValue)
        {
            if (dto.DisplayOrder.Value < 1)
                throw new ArgumentException("DisplayOrder phải lớn hơn hoặc bằng 1.");

            if (existingChoices.Any(c => c.DisplayOrder == dto.DisplayOrder.Value))
                throw new InvalidOperationException($"DisplayOrder {dto.DisplayOrder.Value} đã tồn tại trên trang này.");

            displayOrder = dto.DisplayOrder.Value;
        }
        else
        {
            displayOrder = existingChoices.Any() ? existingChoices.Max(c => c.DisplayOrder) + 1 : 1;
        }

        var entity = _mapper.Map<StoryPageChoiceTemplate>(dto);
        entity.Id = Guid.NewGuid();
        entity.SourcePageId = sourcePageId;
        entity.ChoiceText = dto.ChoiceText.Trim();
        entity.DisplayOrder = displayOrder;
        entity.CreatedAt = DateTime.UtcNow.AddHours(7);

        if (audioFile != null)
        {
            entity.ChoiceAudioUrl = await _cloudinaryService.UploadAudioAsync(audioFile, "SketchTale/choice-audios");
        }
        else if (!string.IsNullOrWhiteSpace(dto.ChoiceAudioUrl))
        {
            entity.ChoiceAudioUrl = dto.ChoiceAudioUrl.Trim();
        }
        else
        {
            entity.ChoiceAudioUrl = await TtsAudioHelper.TryGenerateAndUploadAsync(
                _ttsService,
                _cloudinaryService,
                entity.ChoiceText,
                "choice_audio",
                "SketchTale/choice-audios",
                _logger);
        }

        if (iconFile != null)
        {
            entity.ChoiceIconUrl = await _cloudinaryService.UploadImageAsync(iconFile, "SketchTale/choice-icons");
            await SaveImageToContentManagerGalleryAsync(entity.ChoiceIconUrl);
        }
        else if (!string.IsNullOrWhiteSpace(dto.ChoiceIconUrl))
        {
            entity.ChoiceIconUrl = dto.ChoiceIconUrl.Trim();
        }

        await _unitOfWork.StoryPageChoiceTemplateRepository.AddAsync(entity);
        await _unitOfWork.CompleteAsync();

        entity.TargetPage = targetPage;
        return _mapper.Map<StoryPageChoiceTemplateDto>(entity);
    }

    public async Task<bool> UpdateChoiceAsync(
        Guid choiceId,
        UpdateStoryPageChoiceTemplateDto dto,
        IFormFile? audioFile = null,
        IFormFile? iconFile = null)
    {
        var choice = await _unitOfWork.StoryPageChoiceTemplateRepository.GetByIdWithPagesAsync(choiceId);
        if (choice == null || choice.SourcePage.Status == CommonStatus.Inactive)
            return false;

        await EnsureStoryNotPublishedAsync(choice.SourcePage.StoryTemplateId, "chỉnh sửa lựa chọn");

        var newTargetPageId = dto.TargetPageId ?? choice.TargetPageId;
        if (newTargetPageId == choice.SourcePageId)
            throw new InvalidOperationException("Trang nguồn và trang đích không được trùng nhau.");

        var siblingChoices = (await _unitOfWork.StoryPageChoiceTemplateRepository.GetBySourcePageIdAsync(choice.SourcePageId))
            .Where(c => c.Id != choiceId)
            .ToList();

        if (newTargetPageId != choice.TargetPageId)
        {
            var newTarget = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(newTargetPageId);
            if (newTarget == null || newTarget.Status == CommonStatus.Inactive)
                throw new KeyNotFoundException($"Trang đích với Id {newTargetPageId} không tồn tại.");

            if (newTarget.StoryTemplateId != choice.SourcePage.StoryTemplateId)
                throw new InvalidOperationException("Trang đích phải thuộc cùng một Story Template với trang nguồn.");

            if (siblingChoices.Any(c => c.TargetPageId == newTargetPageId))
                throw new InvalidOperationException("Trang nguồn đã có lựa chọn khác dẫn đến trang đích này.");

            choice.TargetPageId = newTargetPageId;
            choice.TargetPage = newTarget;
        }

        var oldChoiceText = choice.ChoiceText;
        var oldChoiceAudioUrl = choice.ChoiceAudioUrl;

        if (dto.ChoiceText != null)
        {
            if (string.IsNullOrWhiteSpace(dto.ChoiceText))
                throw new ArgumentException("Nội dung lựa chọn (ChoiceText) không được để trống.");

            await ContentSafetyHelper.EnsureNoRestrictedKeywordsAsync(
                _unitOfWork,
                ("Nội dung lựa chọn (ChoiceText)", dto.ChoiceText));

            choice.ChoiceText = dto.ChoiceText.Trim();
        }

        if (dto.DisplayOrder.HasValue)
        {
            if (dto.DisplayOrder.Value < 1)
                throw new ArgumentException("DisplayOrder phải lớn hơn hoặc bằng 1.");

            if (siblingChoices.Any(c => c.DisplayOrder == dto.DisplayOrder.Value))
                throw new InvalidOperationException($"DisplayOrder {dto.DisplayOrder.Value} đã tồn tại trên trang này.");

            choice.DisplayOrder = dto.DisplayOrder.Value;
        }

        if (dto.RequiredCanFly.HasValue)
            choice.RequiredCanFly = dto.RequiredCanFly.Value;

        if (dto.RequiredCanSwim.HasValue)
            choice.RequiredCanSwim = dto.RequiredCanSwim.Value;

        var choiceTextChanged = !string.Equals(oldChoiceText?.Trim(), choice.ChoiceText, StringComparison.Ordinal);

        if (audioFile != null)
        {
            choice.ChoiceAudioUrl = await _cloudinaryService.UploadAudioAsync(audioFile, "SketchTale/choice-audios");
        }
        else if (!string.IsNullOrWhiteSpace(dto.ChoiceAudioUrl))
        {
            choice.ChoiceAudioUrl = dto.ChoiceAudioUrl.Trim();
        }
        else if (choiceTextChanged || string.IsNullOrWhiteSpace(oldChoiceAudioUrl))
        {
            choice.ChoiceAudioUrl = await TtsAudioHelper.TryGenerateAndUploadAsync(
                _ttsService,
                _cloudinaryService,
                choice.ChoiceText,
                "choice_audio",
                "SketchTale/choice-audios",
                _logger);
        }
        else
        {
            choice.ChoiceAudioUrl = oldChoiceAudioUrl;
        }

        if (iconFile != null)
        {
            choice.ChoiceIconUrl = await _cloudinaryService.UploadImageAsync(iconFile, "SketchTale/choice-icons");
            await SaveImageToContentManagerGalleryAsync(choice.ChoiceIconUrl);
        }
        else if (dto.ChoiceIconUrl != null)
        {
            choice.ChoiceIconUrl = string.IsNullOrWhiteSpace(dto.ChoiceIconUrl) ? null : dto.ChoiceIconUrl.Trim();
        }

        choice.UpdatedAt = DateTime.UtcNow.AddHours(7);

        _unitOfWork.StoryPageChoiceTemplateRepository.Update(choice);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> DeleteChoiceAsync(Guid choiceId)
    {
        var choice = await _unitOfWork.StoryPageChoiceTemplateRepository.GetByIdWithPagesAsync(choiceId);
        if (choice == null) return false;

        if (choice.SourcePage != null)
        {
            await EnsureStoryNotPublishedAsync(choice.SourcePage.StoryTemplateId, "xoá lựa chọn");
        }

        // Entity StoryPageChoiceTemplate không có Status nên xóa cứng khỏi DB
        _unitOfWork.StoryPageChoiceTemplateRepository.Delete(choice);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    private async Task EnsureStoryNotPublishedAsync(Guid storyTemplateId, string actionDescription)
    {
        var story = await _unitOfWork.StoryTemplateRepository.GetByIdAsync(storyTemplateId);
        if (story != null && story.Status == CommonStatus.Active)
        {
            throw new InvalidOperationException(
                $"Không thể {actionDescription} khi câu chuyện đang ở trạng thái đã xuất bản (Active). Vui lòng Unpublish truyện trước.");
        }
    }

    public async Task<StoryGraphDto> GetStoryGraphAsync(Guid storyId)
    {
        var story = await _unitOfWork.StoryTemplateRepository.GetByIdAsync(storyId);
        if (story == null || story.Status == CommonStatus.Inactive)
        {
            throw new KeyNotFoundException($"Story template with id {storyId} was not found.");
        }

        var pages = (await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(storyId))
            .OrderBy(p => p.PageNumber)
            .ToList();

        var choices = (await _unitOfWork.StoryPageChoiceTemplateRepository.GetByStoryIdAsync(storyId)).ToList();
        var choicesBySource = choices
            .GroupBy(c => c.SourcePageId)
            .ToDictionary(g => g.Key, g => g.OrderBy(c => c.DisplayOrder).ToList());

        var warnings = StoryGraphValidator.Validate(pages, choices);

        var nodes = pages.Select(page =>
        {
            choicesBySource.TryGetValue(page.Id, out var outgoing);
            return new StoryGraphNodeDto
            {
                PageId = page.Id,
                PageNumber = page.PageNumber,
                RawText = page.RawText,
                BackgroundUrl = page.BackgroundUrl,
                IsStartPage = page.IsStartPage,
                IsEndingPage = page.IsEndingPage,
                ChoicePromptText = page.ChoicePromptText,
                Status = page.Status,
                OutgoingChoices = _mapper.Map<List<StoryPageChoiceTemplateDto>>(outgoing ?? new List<StoryPageChoiceTemplate>())
            };
        }).ToList();

        return new StoryGraphDto
        {
            StoryTemplateId = story.Id,
            Title = story.Title,
            IsGraphValid = warnings.Count == 0,
            ValidationWarnings = warnings,
            Nodes = nodes
        };
    }

    private async Task SaveImageToContentManagerGalleryAsync(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) || !Guid.TryParse(_currentUserService.UserId, out var cmId))
            return;

        var cmProfile = await _unitOfWork.Repository<ContentManagerProfile>().GetByIdAsync(cmId);
        if (cmProfile != null)
        {
            cmProfile.UploadImageUrl ??= new List<string>();
            if (!cmProfile.UploadImageUrl.Contains(imageUrl))
            {
                cmProfile.UploadImageUrl.Add(imageUrl);
                cmProfile.UpdatedAt = DateTime.UtcNow.AddHours(7);
                cmProfile.UpdateBy = cmId;
                _unitOfWork.Repository<ContentManagerProfile>().Update(cmProfile);
            }
        }
        else
        {
            cmProfile = new ContentManagerProfile
            {
                Id = cmId,
                UploadImageUrl = new List<string> { imageUrl },
                CreatedAt = DateTime.UtcNow.AddHours(7),
                CreateBy = cmId
            };
            await _unitOfWork.Repository<ContentManagerProfile>().AddAsync(cmProfile);
        }
    }
}
