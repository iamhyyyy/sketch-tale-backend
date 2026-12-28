using AutoMapper;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using System;

namespace sketch_tale.Application.Services
{
    public class UserStoryCharacterMappingService : IUserStoryCharacterMappingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public UserStoryCharacterMappingService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<IEnumerable<UserStoryCharacterMappingDto>> GetAllAsync()
        {
            var items = await _unitOfWork.UserStoryCharacterMappingRepository.GetAllAsync();

            return _mapper.Map<IEnumerable<UserStoryCharacterMappingDto>>(items);
        }

        public async Task<UserStoryCharacterMappingDto?> GetByIdAsync(Guid id)
        {
            var item = await _unitOfWork.UserStoryCharacterMappingRepository.GetByIdAsync(id);

            return item == null ? null : _mapper.Map<UserStoryCharacterMappingDto>(item);
        }

        public async Task<List<UserStoryCharacterMappingDto>> GetByCharacterIdAsync(Guid charId)
        {
            var items = await _unitOfWork.UserStoryCharacterMappingRepository.GetByCharacterIdAsync(charId);

            return _mapper.Map<List<UserStoryCharacterMappingDto>>(items);
        }

        public async Task<List<UserStoryCharacterMappingDto>> GetByGenerateStoryIdAsync(Guid genStoryId)
        {
            var items = await _unitOfWork.UserStoryCharacterMappingRepository.GetByGenerateStoryIdAsync(genStoryId);

            return _mapper.Map<List<UserStoryCharacterMappingDto>>(items);
        }

        public async Task<UserStoryCharacterMappingDto> AddAsync(CreateUserStoryCharacterMappingDto dto)
        {
            var item = _mapper.Map<UserStoryCharacterMapping>(dto);

            bool canFly;
            bool canSwim;
            CharTypeCategory category;
            bool requiresParentApproval;

            if (item.IsCustomRole)
            {
                var roleCustom = await _unitOfWork.StoryRoleCustomRepository.GetByIdAsync(item.StoryRoleId);
                if (roleCustom == null) throw new Exception("Vai trò trên không tồn tại");
                canFly = roleCustom.CanFly;
                canSwim = roleCustom.CanSwim;
                category = roleCustom.Category;
                requiresParentApproval = roleCustom.RequiresParentApproval;
            }
            else
            {
                var roleTemplate = await _unitOfWork.StoryRoleTemplateRepository.GetByIdAsync(item.StoryRoleId);
                if (roleTemplate == null) throw new Exception("Vai trò trên không tồn tại");
                canFly = roleTemplate.CanFly;
                canSwim = roleTemplate.CanSwim;
                category = roleTemplate.Category;
                requiresParentApproval = roleTemplate.RequiresParentApproval;
            }

            var character = await _unitOfWork.CharacterRepository.GetByIdIncludeCharType(item.CharacterId);

            //check nvat có tồn tại ko
            if (character == null) throw new Exception("Nhân vật trên không tồn tại");
            if (character.Status != CharacterStatus.Approved) throw new Exception("Bạn không có quyền sử dụng nhân vật này");

            var charType = await _unitOfWork.CharTypeRepository.GetByIdAsync(character.AICharacterGenerate.CharTypeId);
            if (charType == null) throw new Exception("Loại nhân vật không tồn tại");

            //check canFly, canSwim
            if (canFly != charType.CanFly) throw new Exception("Nhân vật không thể bơi");
            if (canSwim != charType.CanSwim) throw new Exception("Nhân vật không thể bay");
            if (category != charType.Category) throw new Exception("Nhóm nhân vật không khớp");

            //check coi có cần parent duyệt ko
            item.ParentApprovalStatus = requiresParentApproval
                ? ParentApprovalStatus.Pending
                : ParentApprovalStatus.NotRequired;

            await _unitOfWork.UserStoryCharacterMappingRepository.AddAsync(item);
            await _unitOfWork.CompleteAsync();

            return _mapper.Map<UserStoryCharacterMappingDto>(item);
        }

        public async Task<bool> ApproveChar(Guid id)
        {
            var item = await _unitOfWork.UserStoryCharacterMappingRepository.GetByIdAsync(id);
            if (item == null) return false;

            item.ParentApprovalStatus = ParentApprovalStatus.Approved;

            _unitOfWork.UserStoryCharacterMappingRepository.Update(item);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> RejectChar(Guid id)
        {
            var item = await _unitOfWork.UserStoryCharacterMappingRepository.GetByIdAsync(id);
            if (item == null) return false;

            item.ParentApprovalStatus = ParentApprovalStatus.Rejected;

            _unitOfWork.UserStoryCharacterMappingRepository.Update(item);
            await _unitOfWork.CompleteAsync();
            return true;
        }


        public async Task<bool> Update(Guid id, UpdateUserStoryCharacterMappingDto dto)
        {
            var item = await _unitOfWork.UserStoryCharacterMappingRepository.GetByIdAsync(id);
            if (item == null) return false;

            _mapper.Map(dto, item);

            _unitOfWork.UserStoryCharacterMappingRepository.Update(item);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> Delete(Guid id)
        {
            var item = await _unitOfWork.UserStoryCharacterMappingRepository.GetByIdAsync(id);
            if (item == null) return false;

            item.ParentApprovalStatus = ParentApprovalStatus.Rejected;

            _unitOfWork.UserStoryCharacterMappingRepository.Update(item);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}