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

public class StoryPageTemplateService : IStoryPageTemplateService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAzureTtsService? _ttsService;
    private readonly ILogger<StoryPageTemplateService>? _logger;

    public StoryPageTemplateService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICloudinaryService cloudinaryService,
        ICurrentUserService currentUserService,
        IAzureTtsService? ttsService = null,
        ILogger<StoryPageTemplateService>? logger = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cloudinaryService = cloudinaryService;
        _currentUserService = currentUserService;
        _ttsService = ttsService;
        _logger = logger;
    }

    // Lấy toàn bộ page (bao gồm tất cả status)
    public async Task<IEnumerable<StoryPageTemplateDto>> GetAllPagesByStoryAsync(Guid storyId)
    {
        var pages = await _unitOfWork.StoryPageTemplateRepository.GetAllPagesByStoryIdAsync(storyId);
        return _mapper.Map<IEnumerable<StoryPageTemplateDto>>(pages);
    }

    // Lấy các page chưa bị xoá (Draft / Active)
    public async Task<IEnumerable<StoryPageTemplateDto>> GetPagesByStoryAsync(Guid storyId)
    {
        var pages = await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(storyId);
        return _mapper.Map<IEnumerable<StoryPageTemplateDto>>(pages);
    }

    // Lấy chi tiết page theo ID kèm các lựa chọn đi ra (OutgoingChoices)
    public async Task<StoryPageTemplateDto> GetPageByIdAsync(Guid pageId)
    {
        var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdWithChoicesAsync(pageId);
        if (page == null || page.Status == CommonStatus.Inactive)
        {
            return null!;
        }

        page.OutgoingChoices = page.OutgoingChoices
            .Where(c => c.TargetPage == null || c.TargetPage.Status != CommonStatus.Inactive)
            .OrderBy(c => c.DisplayOrder)
            .ToList();

        return _mapper.Map<StoryPageTemplateDto>(page);
    }

    public async Task<StoryPageTemplateDto> CreatePageAsync(
        Guid storyId,
        CreateStoryPageTemplateDto dto,
        IFormFile? imageFile = null,
        IFormFile? audioFile = null,
        IFormFile? choicePromptAudioFile = null)
    {
        var story = await _unitOfWork.StoryTemplateRepository.GetByIdAsync(storyId);
        if (story == null || story.Status == CommonStatus.Inactive)
        {
            throw new KeyNotFoundException($"Story template with id {storyId} was not found.");
        }

        // Kiểm tra từ khóa hạn chế trước khi xử lý upload / TTS
        await ContentSafetyHelper.EnsureNoRestrictedKeywordsAsync(
            _unitOfWork,
            ("Nội dung trang (RawText)", dto.RawText),
            ("Câu hỏi rẽ nhánh (ChoicePromptText)", dto.ChoicePromptText));

        var existingPages = (await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(storyId)).ToList();

        var entity = _mapper.Map<StoryPageTemplate>(dto);
        entity.StoryTemplateId = storyId;

        // Trang đầu tiên của truyện tự động đặt làm trang bắt đầu
        if (!existingPages.Any())
        {
            entity.IsStartPage = true;
        }
        else if (entity.IsStartPage && existingPages.Any(p => p.IsStartPage))
        {
            throw new InvalidOperationException("Câu chuyện đã có trang bắt đầu. Vui lòng tắt trạng thái trang bắt đầu ở trang cũ trước.");
        }

        if (entity.IsEndingPage)
        {
            if (!string.IsNullOrWhiteSpace(dto.ChoicePromptText) || choicePromptAudioFile != null)
            {
                throw new ArgumentException("Trang kết thúc không được có câu hỏi rẽ nhánh (ChoicePrompt).");
            }
            entity.ChoicePromptText = null;
            entity.ChoicePromptAudioUrl = null;
        }
        else
        {
            entity.ChoicePromptText = string.IsNullOrWhiteSpace(dto.ChoicePromptText) ? null : dto.ChoicePromptText.Trim();
            if (choicePromptAudioFile != null)
            {
                entity.ChoicePromptAudioUrl = await _cloudinaryService.UploadAudioAsync(choicePromptAudioFile, "SketchTale/choice-prompts");
            }
            else if (!string.IsNullOrWhiteSpace(entity.ChoicePromptText))
            {
                entity.ChoicePromptAudioUrl = await TtsAudioHelper.TryGenerateAndUploadAsync(
                    _ttsService,
                    _cloudinaryService,
                    entity.ChoicePromptText,
                    "choice_prompt",
                    "SketchTale/choice-prompts",
                    _logger);
            }
        }

        // PageNumber chỉ dùng làm thứ tự hiển thị khi soạn
        story.TotalPageNumbers += 1;
        entity.PageNumber = story.TotalPageNumbers;

        if (imageFile != null)
        {
            entity.BackgroundUrl = await _cloudinaryService.UploadImageAsync(imageFile, "SketchTale/background");
            await SaveImageToContentManagerGalleryAsync(entity.BackgroundUrl);
        }
        else if (!string.IsNullOrWhiteSpace(dto.BackgroundUrl))
        {
            entity.BackgroundUrl = dto.BackgroundUrl.Trim();
        }
        else
        {
            entity.BackgroundUrl = string.Empty;
        }

        // Ưu tiên file audio upload; nếu không có và có RawText -> fallback TTS (lỗi vẫn lưu audio null)
        if (audioFile != null)
        {
            entity.AudioNarrationUrl = await _cloudinaryService.UploadAudioAsync(audioFile, "SketchTale/audios");
        }
        else if (!string.IsNullOrWhiteSpace(entity.RawText))
        {
            entity.AudioNarrationUrl = await TtsAudioHelper.TryGenerateAndUploadAsync(
                _ttsService,
                _cloudinaryService,
                entity.RawText,
                "page_narration",
                "SketchTale/audios",
                _logger);
        }

        entity.Status = CommonStatus.Draft;

        await _unitOfWork.StoryPageTemplateRepository.AddAsync(entity);
        _unitOfWork.StoryTemplateRepository.Update(story);
        await _unitOfWork.CompleteAsync();

        return _mapper.Map<StoryPageTemplateDto>(entity);
    }

    public async Task<bool> UpdatePageAsync(
        Guid pageId,
        UpdateStoryPageTemplateDto dto,
        IFormFile? imageFile = null,
        IFormFile? audioFile = null,
        IFormFile? choicePromptAudioFile = null)
    {
        var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(pageId);
        if (page == null || page.Status == CommonStatus.Inactive) return false;

        var oldRawText = page.RawText;
        var oldBackgroundUrl = page.BackgroundUrl;
        var oldAudioNarrationUrl = page.AudioNarrationUrl;
        var oldCompositionJson = page.CompositionJson;
        var oldIsStartPage = page.IsStartPage;
        var oldIsEndingPage = page.IsEndingPage;
        var oldChoicePromptText = page.ChoicePromptText;
        var oldChoicePromptAudioUrl = page.ChoicePromptAudioUrl;

        var newIsStartPage = dto.IsStartPage ?? oldIsStartPage;
        var newIsEndingPage = dto.IsEndingPage ?? oldIsEndingPage;

        if (newIsStartPage && !oldIsStartPage)
        {
            var existingPages = await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(page.StoryTemplateId);
            if (existingPages.Any(p => p.Id != pageId && p.IsStartPage))
            {
                throw new InvalidOperationException("Câu chuyện đã có trang bắt đầu khác. Vui lòng tắt trang bắt đầu cũ trước.");
            }
        }

        string? newChoicePromptText = dto.ChoicePromptText != null
            ? (string.IsNullOrWhiteSpace(dto.ChoicePromptText) ? null : dto.ChoicePromptText.Trim())
            : oldChoicePromptText;

        if (newIsEndingPage)
        {
            if (await _unitOfWork.StoryPageTemplateRepository.HasOutgoingChoicesAsync(pageId))
            {
                throw new InvalidOperationException("Không thể đặt là trang kết thúc vì trang đang có lựa chọn đi ra.");
            }

            if (!string.IsNullOrWhiteSpace(dto.ChoicePromptText) || choicePromptAudioFile != null)
            {
                throw new ArgumentException("Trang kết thúc không được có câu hỏi rẽ nhánh (ChoicePrompt).");
            }

            newChoicePromptText = null;
        }

        var effectiveRawText = dto.RawText ?? oldRawText;

        // Kiểm tra từ khóa hạn chế trước khi xử lý upload / TTS
        await ContentSafetyHelper.EnsureNoRestrictedKeywordsAsync(
            _unitOfWork,
            ("Nội dung trang (RawText)", effectiveRawText),
            ("Câu hỏi rẽ nhánh (ChoicePromptText)", newChoicePromptText));

        _mapper.Map(dto, page);

        if (dto.RawText == null) page.RawText = oldRawText;
        if (dto.CompositionJson == null) page.CompositionJson = oldCompositionJson;

        page.IsStartPage = newIsStartPage;
        page.IsEndingPage = newIsEndingPage;
        page.ChoicePromptText = newChoicePromptText;

        if (newIsEndingPage)
        {
            page.ChoicePromptAudioUrl = null;
        }
        else if (choicePromptAudioFile != null)
        {
            page.ChoicePromptAudioUrl = await _cloudinaryService.UploadAudioAsync(choicePromptAudioFile, "SketchTale/choice-prompts");
        }
        else if (string.IsNullOrWhiteSpace(newChoicePromptText))
        {
            page.ChoicePromptAudioUrl = null;
        }
        else if (!string.Equals(oldChoicePromptText?.Trim(), newChoicePromptText, StringComparison.Ordinal)
                 || string.IsNullOrWhiteSpace(oldChoicePromptAudioUrl))
        {
            page.ChoicePromptAudioUrl = await TtsAudioHelper.TryGenerateAndUploadAsync(
                _ttsService,
                _cloudinaryService,
                newChoicePromptText,
                "choice_prompt",
                "SketchTale/choice-prompts",
                _logger);
        }
        else
        {
            page.ChoicePromptAudioUrl = oldChoicePromptAudioUrl;
        }

        if (imageFile != null)
        {
            page.BackgroundUrl = await _cloudinaryService.UploadImageAsync(imageFile, "SketchTale/background");
            await SaveImageToContentManagerGalleryAsync(page.BackgroundUrl);
        }
        else if (!string.IsNullOrWhiteSpace(dto.BackgroundUrl))
        {
            page.BackgroundUrl = dto.BackgroundUrl.Trim();
        }
        else
        {
            page.BackgroundUrl = oldBackgroundUrl;
        }

        // Ưu tiên file audio upload; nếu text đổi hoặc chưa có audio -> thử TTS (lỗi fallback null)
        if (audioFile != null)
        {
            page.AudioNarrationUrl = await _cloudinaryService.UploadAudioAsync(audioFile, "SketchTale/audios");
        }
        else if (string.IsNullOrWhiteSpace(page.RawText))
        {
            page.AudioNarrationUrl = null;
        }
        else if (!string.Equals(oldRawText?.Trim(), page.RawText.Trim(), StringComparison.Ordinal)
                 || string.IsNullOrWhiteSpace(oldAudioNarrationUrl))
        {
            page.AudioNarrationUrl = await TtsAudioHelper.TryGenerateAndUploadAsync(
                _ttsService,
                _cloudinaryService,
                page.RawText,
                "page_narration",
                "SketchTale/audios",
                _logger);
        }
        else
        {
            page.AudioNarrationUrl = oldAudioNarrationUrl;
        }

        page.UpdatedAt = DateTime.UtcNow.AddHours(7);

        _unitOfWork.StoryPageTemplateRepository.Update(page);
        await _unitOfWork.CompleteAsync();
        return true;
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

    public async Task<bool> DeletePageAsync(Guid pageId)
    {
        var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(pageId);
        if (page == null || page.Status == CommonStatus.Inactive) return false;

        if (await _unitOfWork.StoryPageTemplateRepository.HasChoicesAsync(pageId))
        {
            throw new InvalidOperationException("Không thể xoá trang đang có lựa chọn đi vào hoặc đi ra. Vui lòng xoá các lựa chọn liên quan trước.");
        }

        var remainingPages = (await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(page.StoryTemplateId)).ToList();
        if (page.IsStartPage && remainingPages.Any(p => p.Id != page.Id))
        {
            throw new InvalidOperationException("Không thể xoá trang bắt đầu khi truyện vẫn còn trang khác. Vui lòng chọn trang khác làm trang bắt đầu trước.");
        }

        var story = await _unitOfWork.StoryTemplateRepository.GetByIdAsync(page.StoryTemplateId);
        if (story != null && story.TotalPageNumbers > 0)
        {
            story.TotalPageNumbers -= 1;
            story.UpdatedAt = DateTime.UtcNow.AddHours(7);
            _unitOfWork.StoryTemplateRepository.Update(story);
        }

        page.Status = CommonStatus.Inactive;
        page.UpdatedAt = DateTime.UtcNow.AddHours(7);
        _unitOfWork.StoryPageTemplateRepository.Update(page);

        // Cập nhật lại số thứ tự hiển thị của các trang đứng sau trang vừa xóa
        var laterPages = remainingPages.Where(p => p.Id != page.Id && p.PageNumber > page.PageNumber);
        foreach (var p in laterPages)
        {
            p.PageNumber -= 1;
            p.UpdatedAt = DateTime.UtcNow.AddHours(7);
            _unitOfWork.StoryPageTemplateRepository.Update(p);
        }

        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> ReorderPagesAsync(Guid storyId, ReorderStoryPagesDto dto)
    {
        var story = await _unitOfWork.StoryTemplateRepository.GetByIdAsync(storyId);
        if (story == null || story.Status == CommonStatus.Inactive)
        {
            throw new KeyNotFoundException($"Story template with id {storyId} was not found.");
        }

        var pages = (await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(storyId)).ToList();
        if (!pages.Any())
        {
            throw new InvalidOperationException("Câu chuyện chưa có trang nào để sắp xếp.");
        }

        if (dto.OrderedPageIds == null || dto.OrderedPageIds.Count != pages.Count)
        {
            throw new ArgumentException($"Số lượng trang gửi lên ({dto.OrderedPageIds?.Count ?? 0}) không khớp với số lượng trang hiện tại ({pages.Count}).");
        }

        if (dto.OrderedPageIds.Distinct().Count() != dto.OrderedPageIds.Count)
        {
            throw new ArgumentException("Danh sách trang gửi lên chứa Id bị trùng lặp.");
        }

        var pageDict = pages.ToDictionary(p => p.Id);

        for (int i = 0; i < dto.OrderedPageIds.Count; i++)
        {
            var pageId = dto.OrderedPageIds[i];
            if (!pageDict.TryGetValue(pageId, out var page))
            {
                throw new ArgumentException($"Trang với Id {pageId} không tồn tại hoặc không thuộc câu chuyện này.");
            }

            page.PageNumber = i + 1;
            page.UpdatedAt = DateTime.UtcNow.AddHours(7);
            _unitOfWork.StoryPageTemplateRepository.Update(page);
        }

        story.TotalPageNumbers = pages.Count;
        story.UpdatedAt = DateTime.UtcNow.AddHours(7);
        _unitOfWork.StoryTemplateRepository.Update(story);

        await _unitOfWork.CompleteAsync();
        return true;
    }
}
