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

public class StoryRoleCustomService : IStoryRoleCustomService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;

    public StoryRoleCustomService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUserService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    public async Task<IEnumerable<StoryRoleCustomDto>> GetRolesByStoryAsync(Guid storyCustomId)
    {
        await CustomStoryAccessHelper.GetReadableStoryAsync(_unitOfWork, storyCustomId, _currentUserService);

        var roles = await _unitOfWork.StoryRoleCustomRepository.GetRolesByStoryIdAsync(storyCustomId);
        return _mapper.Map<IEnumerable<StoryRoleCustomDto>>(roles);
    }

    public async Task<StoryRoleCustomDto?> GetByIdAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var role = await _unitOfWork.StoryRoleCustomRepository.GetByIdAsync(id);
        if (role == null) return null;

        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, role.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);
        return _mapper.Map<StoryRoleCustomDto>(role);
    }

    public async Task<StoryRoleCustomDto> CreateRoleAsync(Guid storyCustomId, CreateStoryRoleCustomDto dto)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, storyCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        var role = new StoryRoleCustom
        {
            Id = Guid.NewGuid(),
            StoryCustomId = storyCustomId,
            StoryRoleType = dto.StoryRoleType,
            RoleName = dto.RoleName,
            Description = dto.Description,
            AllowCustomCharacter = dto.AllowCustomCharacter,
            Category = dto.Category,
            CanFly = dto.CanFly,
            CanSwim = dto.CanSwim,
            RequiresParentApproval = dto.RequiresParentApproval,
            DefaultAssetUrl = dto.DefaultAssetUrl,
            Status = CommonStatus.Active,
            CreatedAt = DateTime.UtcNow.AddHours(7),
            CreateBy = parentId
        };

        await _unitOfWork.StoryRoleCustomRepository.AddAsync(role);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, storyCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return _mapper.Map<StoryRoleCustomDto>(role);
    }

    public async Task<bool> UpdateRoleAsync(Guid id, UpdateStoryRoleCustomDto dto)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var role = await _unitOfWork.StoryRoleCustomRepository.GetByIdAsync(id);
        if (role == null) return false;

        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, role.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        role.StoryRoleType = dto.StoryRoleType;
        role.RoleName = dto.RoleName;
        role.Description = dto.Description;
        role.AllowCustomCharacter = dto.AllowCustomCharacter;
        role.Category = dto.Category;
        role.CanFly = dto.CanFly;
        role.CanSwim = dto.CanSwim;
        role.RequiresParentApproval = dto.RequiresParentApproval;
        role.DefaultAssetUrl = dto.DefaultAssetUrl;
        role.Status = dto.Status;
        role.UpdatedAt = DateTime.UtcNow.AddHours(7);
        role.UpdateBy = parentId;

        _unitOfWork.StoryRoleCustomRepository.Update(role);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, role.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> DeleteRoleAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var role = await _unitOfWork.StoryRoleCustomRepository.GetByIdAsync(id);
        if (role == null) return false;

        await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, role.StoryCustomId, parentId);

        role.Status = CommonStatus.Inactive;
        role.UpdatedAt = DateTime.UtcNow.AddHours(7);
        role.UpdateBy = parentId;

        _unitOfWork.StoryRoleCustomRepository.Update(role);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, role.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }
}
