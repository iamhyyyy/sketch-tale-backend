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
using System.Threading.Tasks;

namespace sketch_tale.Application.Services;

public class StoryPageChoiceCustomService : IStoryPageChoiceCustomService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly IAzureTtsService _ttsService;

    public StoryPageChoiceCustomService(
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

    public async Task<IEnumerable<StoryPageChoiceCustomDto>> GetChoicesByPageAsync(Guid pageId)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, pageId, parentId);

        var choices = await _unitOfWork.StoryPageChoiceCustomRepository.GetChoicesByPageIdAsync(pageId);
        return _mapper.Map<IEnumerable<StoryPageChoiceCustomDto>>(choices);
    }

    public async Task<StoryPageChoiceCustomDto?> GetChoiceByIdAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var choice = await _unitOfWork.StoryPageChoiceCustomRepository.GetByIdAsync(id);
        if (choice == null) return null;

        await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, choice.SourcePageId, parentId);
        return _mapper.Map<StoryPageChoiceCustomDto>(choice);
    }

    public async Task<StoryPageChoiceCustomDto> CreateChoiceAsync(
        Guid pageId,
        CreateStoryPageChoiceCustomDto dto,
        IFormFile? audioFile,
        IFormFile? iconFile)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var sourcePage = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, pageId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, sourcePage.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        if (pageId == dto.TargetPageId)
        {
            throw new ArgumentException("Trang nguồn và trang đích không được trùng nhau.");
        }

        var targetPage = await _unitOfWork.StoryPageCustomRepository.GetByIdAsync(dto.TargetPageId);
        if (targetPage == null || targetPage.Status == CommonStatus.Inactive || targetPage.StoryCustomId != sourcePage.StoryCustomId)
        {
            throw new InvalidOperationException("Trang đích không tồn tại hoặc không thuộc cùng truyện tùy chỉnh.");
        }

        var choiceAudioUrl = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            audioFile,
            dto.ChoiceText,
            null,
            textChanged: true,
            _ttsService,
            _cloudinaryService,
            "choice_custom",
            "story-custom/choices");

        var iconUrl = iconFile != null && iconFile.Length > 0
            ? await _cloudinaryService.UploadImageAsync(iconFile, "story-custom/choice-icons")
            : null;

        var choice = new StoryPageChoiceCustom
        {
            Id = Guid.NewGuid(),
            SourcePageId = pageId,
            TargetPageId = dto.TargetPageId,
            ChoiceText = dto.ChoiceText,
            ChoiceAudioUrl = choiceAudioUrl,
            ChoiceIconUrl = iconUrl,
            DisplayOrder = dto.DisplayOrder,
            RequiredCanFly = dto.RequiredCanFly,
            RequiredCanSwim = dto.RequiredCanSwim,
            CreatedAt = DateTime.UtcNow.AddHours(7),
            CreateBy = parentId
        };

        await _unitOfWork.StoryPageChoiceCustomRepository.AddAsync(choice);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, sourcePage.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return _mapper.Map<StoryPageChoiceCustomDto>(choice);
    }

    public async Task<bool> UpdateChoiceAsync(
        Guid id,
        UpdateStoryPageChoiceCustomDto dto,
        IFormFile? audioFile,
        IFormFile? iconFile)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var choice = await _unitOfWork.StoryPageChoiceCustomRepository.GetByIdAsync(id);
        if (choice == null) return false;

        var sourcePage = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, choice.SourcePageId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, sourcePage.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        if (choice.SourcePageId == dto.TargetPageId)
        {
            throw new ArgumentException("Trang nguồn và trang đích không được trùng nhau.");
        }

        var targetPage = await _unitOfWork.StoryPageCustomRepository.GetByIdAsync(dto.TargetPageId);
        if (targetPage == null || targetPage.Status == CommonStatus.Inactive || targetPage.StoryCustomId != sourcePage.StoryCustomId)
        {
            throw new InvalidOperationException("Trang đích không tồn tại hoặc không thuộc cùng truyện tùy chỉnh.");
        }

        bool textChanged = !string.Equals(choice.ChoiceText, dto.ChoiceText, StringComparison.Ordinal);

        choice.ChoiceAudioUrl = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            audioFile,
            dto.ChoiceText,
            choice.ChoiceAudioUrl,
            textChanged,
            _ttsService,
            _cloudinaryService,
            "choice_custom",
            "story-custom/choices");

        if (iconFile != null && iconFile.Length > 0)
        {
            choice.ChoiceIconUrl = await _cloudinaryService.UploadImageAsync(iconFile, "story-custom/choice-icons");
        }

        choice.TargetPageId = dto.TargetPageId;
        choice.ChoiceText = dto.ChoiceText;
        choice.DisplayOrder = dto.DisplayOrder;
        choice.RequiredCanFly = dto.RequiredCanFly;
        choice.RequiredCanSwim = dto.RequiredCanSwim;
        choice.UpdatedAt = DateTime.UtcNow.AddHours(7);
        choice.UpdateBy = parentId;

        _unitOfWork.StoryPageChoiceCustomRepository.Update(choice);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, sourcePage.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> DeleteChoiceAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var choice = await _unitOfWork.StoryPageChoiceCustomRepository.GetByIdAsync(id);
        if (choice == null) return false;

        var sourcePage = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, choice.SourcePageId, parentId);

        _unitOfWork.StoryPageChoiceCustomRepository.Delete(choice);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, sourcePage.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }
}
