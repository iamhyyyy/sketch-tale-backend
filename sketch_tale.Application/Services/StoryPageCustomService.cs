using AutoMapper;
using Microsoft.AspNetCore.Http;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Helpers;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services;

public class StoryPageCustomService : IStoryPageCustomService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly IAzureTtsService _ttsService;

    public StoryPageCustomService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUserService,
        ICloudinaryService cloudinaryService,
        IAzureTtsService ttsService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
        _cloudinaryService = cloudinaryService;
        _ttsService = ttsService;
    }

    public async Task<IEnumerable<StoryPageCustomDto>> GetPagesByStoryAsync(Guid storyCustomId)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, storyCustomId, parentId);

        var pages = await _unitOfWork.StoryPageCustomRepository.GetPagesByStoryIdAsync(storyCustomId);
        return _mapper.Map<IEnumerable<StoryPageCustomDto>>(pages);
    }

    public async Task<StoryPageCustomDto?> GetPageByIdAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var page = await _unitOfWork.StoryPageCustomRepository.GetByIdWithChoicesAsync(id);
        if (page == null) return null;

        await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        return _mapper.Map<StoryPageCustomDto>(page);
    }

    public async Task<StoryPageCustomDto> CreatePageAsync(
        Guid storyCustomId,
        CreateStoryPageCustomDto dto,
        IFormFile? backgroundFile,
        IFormFile? audioFile,
        IFormFile? choicePromptAudioFile)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, storyCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        var existingPages = (await _unitOfWork.StoryPageCustomRepository.GetPagesByStoryIdAsync(storyCustomId)).ToList();
        var nextPageNumber = existingPages.Count > 0 ? existingPages.Max(p => p.PageNumber) + 1 : 1;

        var backgroundUrl = backgroundFile != null && backgroundFile.Length > 0
            ? await _cloudinaryService.UploadImageAsync(backgroundFile, "story-custom/backgrounds")
            : dto.BackgroundUrl;

        var narrationAudioUrl = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            audioFile,
            dto.RawText,
            null,
            textChanged: true,
            _ttsService,
            _cloudinaryService,
            "page_custom_narration",
            "story-custom/audios");

        var choicePromptAudioUrl = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            choicePromptAudioFile,
            dto.ChoicePromptText,
            null,
            textChanged: true,
            _ttsService,
            _cloudinaryService,
            "page_custom_prompt",
            "story-custom/audios");

        var now = DateTime.UtcNow.AddHours(7);
        var page = new StoryPageCustom
        {
            Id = Guid.NewGuid(),
            StoryCustomId = storyCustomId,
            PageNumber = nextPageNumber,
            RawText = dto.RawText,
            BackgroundUrl = backgroundUrl,
            AudioNarrationUrl = narrationAudioUrl,
            CompositionJson = dto.CompositionJson,
            IsStartPage = existingPages.Count == 0 || dto.IsStartPage,
            IsEndingPage = dto.IsEndingPage,
            ChoicePromptText = dto.ChoicePromptText,
            ChoicePromptAudioUrl = choicePromptAudioUrl,
            Status = CommonStatus.Active,
            CreatedAt = now,
            UpdatedAt = now,
            CreateBy = parentId
        };

        await _unitOfWork.StoryPageCustomRepository.AddAsync(page);

        story.TotalPageNumbers = existingPages.Count + 1;
        story.UpdatedAt = now;
        _unitOfWork.StoryCustomRepository.Update(story);

        await _unitOfWork.CompleteAsync();
        return _mapper.Map<StoryPageCustomDto>(page);
    }

    public async Task<bool> UpdatePageAsync(
        Guid id,
        UpdateStoryPageCustomDto dto,
        IFormFile? backgroundFile,
        IFormFile? audioFile,
        IFormFile? choicePromptAudioFile)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, id, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        bool rawTextChanged = !string.Equals(page.RawText, dto.RawText, StringComparison.Ordinal);
        bool promptTextChanged = !string.Equals(page.ChoicePromptText, dto.ChoicePromptText, StringComparison.Ordinal);

        if (backgroundFile != null && backgroundFile.Length > 0)
        {
            page.BackgroundUrl = await _cloudinaryService.UploadImageAsync(backgroundFile, "story-custom/backgrounds");
        }
        else if (!string.IsNullOrWhiteSpace(dto.BackgroundUrl))
        {
            page.BackgroundUrl = dto.BackgroundUrl;
        }

        page.AudioNarrationUrl = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            audioFile,
            dto.RawText,
            page.AudioNarrationUrl,
            rawTextChanged,
            _ttsService,
            _cloudinaryService,
            "page_custom_narration",
            "story-custom/audios");

        page.ChoicePromptAudioUrl = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            choicePromptAudioFile,
            dto.ChoicePromptText,
            page.ChoicePromptAudioUrl,
            promptTextChanged,
            _ttsService,
            _cloudinaryService,
            "page_custom_prompt",
            "story-custom/audios");

        page.PageNumber = dto.PageNumber;
        page.RawText = dto.RawText;
        page.CompositionJson = dto.CompositionJson;
        page.IsStartPage = dto.IsStartPage;
        page.IsEndingPage = dto.IsEndingPage;
        page.ChoicePromptText = dto.ChoicePromptText;
        page.Status = dto.Status;
        page.UpdatedAt = DateTime.UtcNow.AddHours(7);
        page.UpdateBy = parentId;

        _unitOfWork.StoryPageCustomRepository.Update(page);
        await SyncTotalPageNumbersAsync(page, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> DeletePageAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, id, parentId);

        page.Status = CommonStatus.Inactive;
        page.UpdatedAt = DateTime.UtcNow.AddHours(7);
        page.UpdateBy = parentId;

        _unitOfWork.StoryPageCustomRepository.Update(page);
        await SyncTotalPageNumbersAsync(page, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    private async Task SyncTotalPageNumbersAsync(StoryPageCustom changedPage, Guid parentId)
    {
        var story = await _unitOfWork.StoryCustomRepository.GetByIdAsync(changedPage.StoryCustomId);
        if (story == null) return;

        var otherActiveCount = (await _unitOfWork.StoryPageCustomRepository.GetPagesByStoryIdAsync(changedPage.StoryCustomId))
            .Count(p => p.Id != changedPage.Id);

        story.TotalPageNumbers = otherActiveCount + (changedPage.Status == CommonStatus.Active ? 1 : 0);
        story.UpdatedAt = DateTime.UtcNow.AddHours(7);
        story.UpdateBy = parentId;
        _unitOfWork.StoryCustomRepository.Update(story);
    }

    public async Task<bool> ReorderPagesAsync(Guid storyCustomId, ReorderCustomPagesDto dto)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, storyCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        var pages = (await _unitOfWork.StoryPageCustomRepository.GetPagesByStoryIdAsync(storyCustomId))
            .ToDictionary(p => p.Id);

        int order = 1;
        foreach (var pageId in dto.OrderedPageIds.Distinct())
        {
            if (pages.TryGetValue(pageId, out var page))
            {
                page.PageNumber = order++;
                page.UpdatedAt = DateTime.UtcNow.AddHours(7);
                page.UpdateBy = parentId;
                _unitOfWork.StoryPageCustomRepository.Update(page);
            }
        }

        await _unitOfWork.CompleteAsync();
        return true;
    }
}
