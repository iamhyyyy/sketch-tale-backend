using AutoMapper;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Helpers;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services;

public class CharacterSlotCustomService : ICharacterSlotCustomService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;

    public CharacterSlotCustomService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUserService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    public async Task<IEnumerable<CharacterSlotCustomDto>> GetSlotsByPageAsync(Guid pageId)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, pageId, parentId);

        var slots = await _unitOfWork.CharacterSlotCustomRepository.GetSlotsByPageIdAsync(pageId);
        return _mapper.Map<IEnumerable<CharacterSlotCustomDto>>(slots);
    }

    public async Task<CharacterSlotCustomDto> CreateSlotAsync(Guid pageId, CreateCharacterSlotCustomDto dto)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, pageId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        var role = await _unitOfWork.StoryRoleCustomRepository.GetByIdAsync(dto.StoryRoleCustomId);
        if (role == null || role.StoryCustomId != page.StoryCustomId)
        {
            throw new KeyNotFoundException("Vai diễn tùy chỉnh không tồn tại hoặc không thuộc truyện này.");
        }

        var slot = new CharacterSlotCustom
        {
            Id = Guid.NewGuid(),
            StoryPageCustomId = pageId,
            StoryRoleCustomId = dto.StoryRoleCustomId,
            PosX = dto.PosX,
            PosY = dto.PosY,
            Scale = dto.Scale,
            FlipHorizontal = dto.FlipHorizontal,
            Status = CommonStatus.Active,
            CreatedAt = DateTime.UtcNow.AddHours(7),
            CreateBy = parentId
        };

        await _unitOfWork.CharacterSlotCustomRepository.AddAsync(slot);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return _mapper.Map<CharacterSlotCustomDto>(slot);
    }

    public async Task<bool> UpdateSlotAsync(Guid id, UpdateCharacterSlotCustomDto dto)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var slot = await _unitOfWork.CharacterSlotCustomRepository.GetByIdAsync(id);
        if (slot == null) return false;

        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, slot.StoryPageCustomId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        var role = await _unitOfWork.StoryRoleCustomRepository.GetByIdAsync(dto.StoryRoleCustomId);
        if (role == null || role.StoryCustomId != page.StoryCustomId)
        {
            throw new KeyNotFoundException("Vai diễn tùy chỉnh không tồn tại hoặc không thuộc truyện này.");
        }

        slot.StoryRoleCustomId = dto.StoryRoleCustomId;
        slot.PosX = dto.PosX;
        slot.PosY = dto.PosY;
        slot.Scale = dto.Scale;
        slot.FlipHorizontal = dto.FlipHorizontal;
        slot.Status = dto.Status;
        slot.UpdatedAt = DateTime.UtcNow.AddHours(7);
        slot.UpdateBy = parentId;

        _unitOfWork.CharacterSlotCustomRepository.Update(slot);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> DeleteSlotAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var slot = await _unitOfWork.CharacterSlotCustomRepository.GetByIdAsync(id);
        if (slot == null) return false;

        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, slot.StoryPageCustomId, parentId);

        slot.Status = CommonStatus.Inactive;
        slot.UpdatedAt = DateTime.UtcNow.AddHours(7);
        slot.UpdateBy = parentId;

        _unitOfWork.CharacterSlotCustomRepository.Update(slot);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }
}
