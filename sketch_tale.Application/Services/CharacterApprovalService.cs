using AutoMapper;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services
{
    public class CharacterApprovalService : ICharacterApprovalService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;

        public CharacterApprovalService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ICurrentUserService currentUserService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _currentUserService = currentUserService;
        }

        public async Task<List<CharacterApprovalDto>> GetPendingCharactersForParentAsync(Guid parentProfileId)
        {
            var characters = await _unitOfWork.CharacterRepository.GetPendingCharactersByParentIdAsync(parentProfileId);
            return _mapper.Map<List<CharacterApprovalDto>>(characters);
        }

        public async Task<List<CharacterApprovalDto>> GetAllCharactersByChildIdAsync(Guid childProfileId)
        {
            if (childProfileId == Guid.Empty && Guid.TryParse(_currentUserService.UserId, out var currentUserId))
            {
                childProfileId = currentUserId;
            }

            if (childProfileId == Guid.Empty)
                throw new ArgumentException("ChildId không hợp lệ.");

            var childProfile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(childProfileId);
            if (childProfile == null)
                throw new KeyNotFoundException($"Không tìm thấy hồ sơ của bé với Id {childProfileId}.");

            if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
            {
                var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(loggedInUserId);
                if (currentChild != null)
                {
                    if (currentChild.Id != childProfileId)
                        throw new UnauthorizedAccessException("Bé không có quyền xem danh sách nhân vật của bé khác.");
                }
                else if (childProfile.ParentProfileId != loggedInUserId)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền xem danh sách nhân vật của bé này.");
                }
            }

            var characters = await _unitOfWork.CharacterRepository.GetCharactersByChildIdAsync(childProfileId);
            return _mapper.Map<List<CharacterApprovalDto>>(characters);
        }

        public async Task<CharacterApprovalDto> GetCharacterDetailForParentAsync(Guid characterId, Guid parentProfileId)
        {
            var character = await _unitOfWork.CharacterRepository.GetCharacterWithDetailsAsync(characterId);
            if (character == null)
                throw new KeyNotFoundException("Không tìm thấy nhân vật.");

            if (character.ChildProfile == null || character.ChildProfile.ParentProfileId != parentProfileId)
                throw new UnauthorizedAccessException("Bạn không có quyền xem nhân vật này.");

            return _mapper.Map<CharacterApprovalDto>(character);
        }

        public async Task<bool> ApproveCharacterAsync(Guid characterId, Guid parentProfileId)
        {
            var character = await _unitOfWork.CharacterRepository.GetByIdAsync(characterId);
            if (character == null)
                throw new KeyNotFoundException("Không tìm thấy nhân vật.");

            var child = await _unitOfWork.ChildProfileRepository.GetByIdAsync(character.ChildProfileId);
            if (child == null || child.ParentProfileId != parentProfileId)
                throw new UnauthorizedAccessException("Bạn không có quyền thao tác trên nhân vật này.");

            if (character.Status != CharacterStatus.Pending)
                throw new InvalidOperationException($"Nhân vật đang ở trạng thái '{character.Status}', chỉ có thể phê duyệt khi ở trạng thái Chờ duyệt (Pending).");

            character.Status = CharacterStatus.Approved;
            _unitOfWork.CharacterRepository.Update(character);

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> RejectCharacterAsync(Guid characterId, Guid parentProfileId)
        {
            var character = await _unitOfWork.CharacterRepository.GetByIdAsync(characterId);
            if (character == null)
                throw new KeyNotFoundException("Không tìm thấy nhân vật.");

            var child = await _unitOfWork.ChildProfileRepository.GetByIdAsync(character.ChildProfileId);
            if (child == null || child.ParentProfileId != parentProfileId)
                throw new UnauthorizedAccessException("Bạn không có quyền thao tác trên nhân vật này.");

            if (character.Status != CharacterStatus.Pending)
                throw new InvalidOperationException($"Nhân vật đang ở trạng thái '{character.Status}', chỉ có thể từ chối khi ở trạng thái Chờ duyệt (Pending).");

            character.Status = CharacterStatus.Rejected;
            _unitOfWork.CharacterRepository.Update(character);

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> AcceptCharacterPreviewAsync(Guid characterId, Guid childProfileId)
        {
            var character = await ValidatePreviewAccessAsync(characterId, childProfileId);

            character.Status = CharacterStatus.Pending;
            _unitOfWork.CharacterRepository.Update(character);

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> CancelCharacterPreviewAsync(Guid characterId, Guid childProfileId)
        {
            var character = await ValidatePreviewAccessAsync(characterId, childProfileId);

            character.Status = CharacterStatus.Hidden;
            _unitOfWork.CharacterRepository.Update(character);

            // Chỉ hoàn 1 lượt tạo trong ngày khi tất cả nhân vật cùng bức vẽ đều đã bị hủy (không còn con nào ở Preview/Pending/Approved/Rejected)
            var hasOtherCharactersInDrawing = await _unitOfWork.CharacterRepository
                .HasOtherNonHiddenCharactersInSameDrawingAsync(characterId);

            if (!hasOtherCharactersInDrawing)
            {
                var child = await _unitOfWork.ChildProfileRepository.GetByIdAsync(character.ChildProfileId);
                if (child != null && child.RemainingCharacterLimit < child.DailyCharacterLimit)
                {
                    child.RemainingCharacterLimit = Math.Min(
                        child.DailyCharacterLimit,
                        child.RemainingCharacterLimit + 1);
                    _unitOfWork.ChildProfileRepository.Update(child);
                }
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }

        private async Task<Domain.Entities.Character> ValidatePreviewAccessAsync(Guid characterId, Guid childProfileId)
        {
            if (childProfileId == Guid.Empty)
            {
                if (_currentUserService.IsInRole("parent"))
                {
                    throw new ArgumentException("Phụ huynh vui lòng chọn hồ sơ bé (ChildProfileId).");
                }

                if (Guid.TryParse(_currentUserService.UserId, out var currentUserId))
                {
                    childProfileId = currentUserId;
                }
            }

            var character = await _unitOfWork.CharacterRepository.GetByIdAsync(characterId);
            if (character == null)
                throw new KeyNotFoundException("Không tìm thấy nhân vật.");

            if (childProfileId != Guid.Empty && character.ChildProfileId != childProfileId)
                throw new UnauthorizedAccessException("Nhân vật không thuộc về bé này.");

            if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId)
                && loggedInUserId != character.ChildProfileId)
            {
                var ownerChild = await _unitOfWork.ChildProfileRepository.GetByIdAsync(character.ChildProfileId);
                if (ownerChild == null || ownerChild.ParentProfileId != loggedInUserId)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền thao tác trên nhân vật của bé khác.");
                }
            }

            if (character.Status != CharacterStatus.Preview)
                throw new InvalidOperationException($"Nhân vật đang ở trạng thái '{character.Status}', chỉ có thể thao tác khi ở trạng thái Preview.");

            return character;
        }

        public async Task<CharacterApprovalDto> UpdateCharacterNameAsync(Guid characterId, UpdateCharacterNameDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Name))
                throw new ArgumentException("Tên nhân vật không được để trống.");

            var character = await _unitOfWork.CharacterRepository.GetCharacterWithDetailsAsync(characterId);
            if (character == null)
                throw new KeyNotFoundException("Không tìm thấy nhân vật.");

            if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
            {
                var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(loggedInUserId);
                if (currentChild != null)
                {
                    if (character.ChildProfileId != currentChild.Id)
                        throw new UnauthorizedAccessException("Bé không có quyền đổi tên nhân vật của bé khác.");
                }
                else if (character.ChildProfile != null && character.ChildProfile.ParentProfileId != loggedInUserId)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền đổi tên nhân vật này.");
                }
            }

            character.Name = dto.Name.Trim();
            character.UpdatedAt = DateTime.UtcNow.AddHours(7);
            _unitOfWork.CharacterRepository.Update(character);

            await _unitOfWork.CompleteAsync();
            return _mapper.Map<CharacterApprovalDto>(character);
        }
    }
}
