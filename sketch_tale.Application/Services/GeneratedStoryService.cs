using AutoMapper;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services
{
    public class GeneratedStoryService : IGeneratedStoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;

        public GeneratedStoryService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ICurrentUserService currentUserService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _currentUserService = currentUserService;
        }

        // 1. BÉ TẠO TRUYỆN
        public async Task<GeneratedStoryDto> GenerateStoryAsync(GenerateStoryRequestDto request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            // Xác định ChildProfileId (từ request hoặc từ JWT token của bé)
            var childProfileId = request.ChildProfileId ?? Guid.Empty;
            if (childProfileId == Guid.Empty && Guid.TryParse(_currentUserService.UserId, out var currentUserId))
            {
                childProfileId = currentUserId;
            }

            if (childProfileId == Guid.Empty)
                throw new ArgumentException("ChildProfileId không hợp lệ hoặc không xác định được tài khoản bé.");

            // Kiểm tra hồ sơ bé
            var child = await _unitOfWork.ChildProfileRepository.GetByIdAsync(childProfileId);
            if (child == null)
                throw new KeyNotFoundException("Không tìm thấy hồ sơ của bé.");

            // Kiểm tra StoryTemplate tồn tại và đang hoạt động
            var storyTemplate = await _unitOfWork.StoryTemplateRepository.GetByIdAsync(request.StoryTemplateId);
            if (storyTemplate == null || storyTemplate.Status == CommonStatus.Inactive)
                throw new KeyNotFoundException("Không tìm thấy câu chuyện mẫu hoặc câu chuyện chưa được kích hoạt.");

            // Tìm trang bắt đầu (IsStartPage) của truyện
            var pages = (await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(request.StoryTemplateId)).ToList();
            if (!pages.Any())
                throw new InvalidOperationException("Câu chuyện chưa có trang nào.");

            var startPage = pages.FirstOrDefault(p => p.IsStartPage);
            if (startPage == null)
                throw new InvalidOperationException("Truyện chưa cấu hình trang bắt đầu (IsStartPage).");

            // Tạo bản ghi GeneratedStory (SourceType = Template để thỏa ràng buộc CK_GeneratedStory_ExclusiveSource)
            var generatedStory = new GeneratedStory
            {
                ChildProfileId = childProfileId,
                SourceType = StorySourceType.Template,
                StoryTemplateId = request.StoryTemplateId,
                StoryCustomId = null,
                LastPageTemplateId = startPage.Id,
                LastPageCustomId = null,
                UnlockedEndingPageIdsJson = "[]",
                IsFavorite = false,
                Status = GeneratedStoryStatus.InProgress,
                LastPageRead = 0,
                CreatedAt = DateTime.UtcNow.AddHours(7),
                CreateBy = childProfileId
            };
            await _unitOfWork.GeneratedStoryRepository.AddAsync(generatedStory);
            await _unitOfWork.CompleteAsync();

            return _mapper.Map<GeneratedStoryDto>(generatedStory);
        }

        public async Task<GeneratedStoryDetailsDto> GetGeneratedStoryByIdAsync(Guid id)
        {
            var story = await _unitOfWork.GeneratedStoryRepository.GetByIdWithDetailsAsync(id);
            if (story == null || story.Status == GeneratedStoryStatus.Hidden)
                throw new KeyNotFoundException($"Không tìm thấy câu chuyện đã tạo với ID: {id}");

            return _mapper.Map<GeneratedStoryDetailsDto>(story);
        }

        public async Task<List<GeneratedStoryDetailsDto>> GetGeneratedStoriesByChildProfileIdAsync(Guid childProfileId)
        {
            var child = await _unitOfWork.ChildProfileRepository.GetByIdAsync(childProfileId);
            if (child == null)
                throw new KeyNotFoundException($"Không tìm thấy hồ sơ của bé với ID: {childProfileId}");

            var stories = await _unitOfWork.GeneratedStoryRepository.GetByChildProfileIdAsync(childProfileId);
            return _mapper.Map<List<GeneratedStoryDetailsDto>>(stories);
        }

        public async Task<GeneratedStoryPageStateDto> GetCurrentPageAsync(Guid generatedStoryId)
        {
            var story = await _unitOfWork.GeneratedStoryRepository.GetByIdWithDetailsAsync(generatedStoryId);
            if (story == null || story.Status == GeneratedStoryStatus.Hidden)
                throw new KeyNotFoundException($"Không tìm thấy câu chuyện đã tạo với ID: {generatedStoryId}");

            if (story.SourceType != StorySourceType.Template || !story.StoryTemplateId.HasValue)
                throw new InvalidOperationException("Luồng đọc hiện tại chỉ hỗ trợ truyện Template.");

            var storyTemplateId = story.StoryTemplateId.Value;
            var currentPageId = story.LastPageTemplateId;
            if (!currentPageId.HasValue)
            {
                var pages = await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(storyTemplateId);
                currentPageId = pages.FirstOrDefault(p => p.IsStartPage)?.Id;
            }

            if (!currentPageId.HasValue)
                throw new InvalidOperationException("Truyện chưa có trang hiện tại hoặc trang bắt đầu.");

            var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdWithChoicesAsync(currentPageId.Value);
            if (page == null || page.Status == CommonStatus.Inactive)
                throw new KeyNotFoundException($"Trang truyện hiện tại với ID {currentPageId.Value} không tồn tại.");

            var roles = (await _unitOfWork.StoryRoleTemplateRepository.GetRolesByStoryIdAsync(storyTemplateId)).ToList();
            var (canFly, canSwim) = await GetMainCharacterCapabilitiesAsync(story, roles);

            // Lấy danh sách slot nhân vật trên trang và map nhân vật bé đã gán
            var slots = (await _unitOfWork.CharacterSlotTemplateRepository.GetSlotsByPageIdAsync(page.Id)).ToList();
            var roleDict = roles.ToDictionary(r => r.Id);
            var mappingByRole = story.UserStoryCharacterMappings
                .Where(m => m.StoryRoleTemplateId.HasValue)
                .ToDictionary(m => m.StoryRoleTemplateId!.Value, m => m);

            var slotDtos = new List<GeneratedStorySlotDto>();
            foreach (var slot in slots)
            {
                roleDict.TryGetValue(slot.StoryRoleTemplateId, out var role);
                mappingByRole.TryGetValue(slot.StoryRoleTemplateId, out var mapping);

                Character? assignedCharacter = null;
                if (mapping != null)
                {
                    assignedCharacter = await _unitOfWork.CharacterRepository.GetByIdAsync(mapping.CharacterId);
                }

                slotDtos.Add(new GeneratedStorySlotDto
                {
                    SlotId = slot.Id,
                    StoryRoleTemplateId = slot.StoryRoleTemplateId,
                    RoleName = role?.RoleName ?? string.Empty,
                    StoryRoleType = role?.StoryRoleType ?? StoryRoleType.Other,
                    PosX = slot.PosX,
                    PosY = slot.PosY,
                    Scale = slot.Scale,
                    FlipHorizontal = slot.FlipHorizontal,
                    CharacterId = assignedCharacter?.Id,
                    CharacterName = assignedCharacter?.Name,
                    ImageUrl = assignedCharacter?.FinalImageUrl ?? role?.DefaultAssetUrl
                });
            }

            // Lấy danh sách lựa chọn đi ra từ trang hiện tại và đánh dấu IsAvailable
            var choices = page.OutgoingChoices
                .Where(c => c.TargetPage == null || c.TargetPage.Status != CommonStatus.Inactive)
                .OrderBy(c => c.DisplayOrder)
                .Select(c =>
                {
                    string? reason = null;
                    if (c.RequiredCanFly && !canFly)
                        reason = "Nhân vật chính cần có khả năng bay để chọn hướng này.";
                    else if (c.RequiredCanSwim && !canSwim)
                        reason = "Nhân vật chính cần có khả năng bơi để chọn hướng này.";

                    return new GeneratedStoryChoiceOptionDto
                    {
                        Id = c.Id,
                        TargetPageId = c.TargetPageId,
                        ChoiceText = c.ChoiceText,
                        ChoiceAudioUrl = c.ChoiceAudioUrl,
                        ChoiceIconUrl = c.ChoiceIconUrl,
                        DisplayOrder = c.DisplayOrder,
                        RequiredCanFly = c.RequiredCanFly,
                        RequiredCanSwim = c.RequiredCanSwim,
                        IsAvailable = reason == null,
                        UnavailableReason = reason
                    };
                })
                .ToList();

            var quizzes = await _unitOfWork.StoryQuizTemplateRepository.GetQuizzesByPageIdAsync(page.Id);

            return new GeneratedStoryPageStateDto
            {
                GeneratedStoryId = story.Id,
                SourceType = story.SourceType,
                StoryTemplateId = storyTemplateId,
                StoryStatus = story.Status,
                LastPageRead = story.LastPageRead,
                UnlockedEndingPageIds = ParseUnlockedEndings(story.UnlockedEndingPageIdsJson),
                PageId = page.Id,
                PageNumber = page.PageNumber,
                RawText = page.RawText,
                BackgroundUrl = page.BackgroundUrl,
                AudioNarrationUrl = page.AudioNarrationUrl,
                CompositionJson = page.CompositionJson,
                IsStartPage = page.IsStartPage,
                IsEndingPage = page.IsEndingPage,
                ChoicePromptText = page.ChoicePromptText,
                ChoicePromptAudioUrl = page.ChoicePromptAudioUrl,
                Slots = slotDtos,
                Choices = choices,
                Quizzes = _mapper.Map<List<StoryQuizTemplateDto>>(quizzes)
            };
        }

        public async Task<GeneratedStoryPageStateDto> ChooseNextPageAsync(Guid generatedStoryId, ChooseStoryChoiceRequestDto request)
        {
            if (request == null || request.ChoiceId == Guid.Empty)
                throw new ArgumentException("ChoiceId không hợp lệ.");

            if (request.DecisionTimeSeconds < 0)
                throw new ArgumentException("DecisionTimeSeconds không hợp lệ.");

            var story = await _unitOfWork.GeneratedStoryRepository.GetByIdForReadingAsync(generatedStoryId);
            if (story == null || story.Status == GeneratedStoryStatus.Hidden)
                throw new KeyNotFoundException($"Không tìm thấy câu chuyện đã tạo với ID: {generatedStoryId}");

            if (story.SourceType != StorySourceType.Template || !story.StoryTemplateId.HasValue)
                throw new InvalidOperationException("Luồng đọc hiện tại chỉ hỗ trợ truyện Template.");

            if (!story.LastPageTemplateId.HasValue)
                throw new InvalidOperationException("Truyện chưa xác định trang hiện tại.");

            var currentPage = await _unitOfWork.StoryPageTemplateRepository.GetByIdWithChoicesAsync(story.LastPageTemplateId.Value);
            if (currentPage == null || currentPage.Status == CommonStatus.Inactive)
                throw new KeyNotFoundException("Trang hiện tại không tồn tại.");

            var choice = currentPage.OutgoingChoices.FirstOrDefault(c => c.Id == request.ChoiceId);
            if (choice == null)
                throw new InvalidOperationException("Lựa chọn không hợp lệ hoặc không thuộc trang hiện tại.");

            var roles = (await _unitOfWork.StoryRoleTemplateRepository.GetRolesByStoryIdAsync(story.StoryTemplateId.Value)).ToList();
            var (canFly, canSwim) = await GetMainCharacterCapabilitiesAsync(story, roles);

            if (choice.RequiredCanFly && !canFly)
                throw new InvalidOperationException("Nhân vật chính không biết bay nên không thể chọn hướng đi này.");

            if (choice.RequiredCanSwim && !canSwim)
                throw new InvalidOperationException("Nhân vật chính không biết bơi nên không thể chọn hướng đi này.");

            var targetPage = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(choice.TargetPageId);
            if (targetPage == null || targetPage.Status == CommonStatus.Inactive)
                throw new InvalidOperationException("Trang đích không tồn tại hoặc đã bị ẩn.");

            story.LastPageTemplateId = targetPage.Id;
            story.LastPageRead += 1;
            story.UpdatedAt = DateTime.UtcNow.AddHours(7);

            if (targetPage.IsEndingPage)
            {
                var unlocked = ParseUnlockedEndings(story.UnlockedEndingPageIdsJson);
                if (!unlocked.Contains(targetPage.Id))
                {
                    unlocked.Add(targetPage.Id);
                    story.UnlockedEndingPageIdsJson = JsonSerializer.Serialize(unlocked);
                }
                story.Status = GeneratedStoryStatus.Completed;
            }

            _unitOfWork.GeneratedStoryRepository.Update(story);
            await _unitOfWork.CompleteAsync();

            return await GetCurrentPageAsync(generatedStoryId);
        }

        public async Task<GeneratedStoryPageStateDto> RestartStoryAsync(Guid generatedStoryId)
        {
            var story = await _unitOfWork.GeneratedStoryRepository.GetByIdForReadingAsync(generatedStoryId);
            if (story == null || story.Status == GeneratedStoryStatus.Hidden)
                throw new KeyNotFoundException($"Không tìm thấy câu chuyện đã tạo với ID: {generatedStoryId}");

            if (story.SourceType != StorySourceType.Template || !story.StoryTemplateId.HasValue)
                throw new InvalidOperationException("Luồng đọc hiện tại chỉ hỗ trợ truyện Template.");

            var pages = await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(story.StoryTemplateId.Value);
            var startPage = pages.FirstOrDefault(p => p.IsStartPage);
            if (startPage == null)
                throw new InvalidOperationException("Truyện chưa cấu hình trang bắt đầu (IsStartPage).");

            story.LastPageTemplateId = startPage.Id;
            story.LastPageRead = 0;
            story.Status = GeneratedStoryStatus.InProgress;
            story.UpdatedAt = DateTime.UtcNow.AddHours(7);

            _unitOfWork.GeneratedStoryRepository.Update(story);
            await _unitOfWork.CompleteAsync();

            return await GetCurrentPageAsync(generatedStoryId);
        }

        private async Task<(bool CanFly, bool CanSwim)> GetMainCharacterCapabilitiesAsync(
            GeneratedStory story,
            List<StoryRoleTemplate> roles)
        {
            var mainRoleIds = roles
                .Where(r => r.StoryRoleType == StoryRoleType.MainCharacter)
                .Select(r => r.Id)
                .ToHashSet();

            var mainMapping = story.UserStoryCharacterMappings
                .FirstOrDefault(m => m.StoryRoleTemplateId.HasValue && mainRoleIds.Contains(m.StoryRoleTemplateId.Value));

            if (mainMapping != null)
            {
                var character = await _unitOfWork.CharacterRepository.GetByIdIncludeCharType(mainMapping.CharacterId);
                if (character?.AICharacterGenerate != null)
                {
                    var charType = await _unitOfWork.CharTypeRepository.GetByIdAsync(character.AICharacterGenerate.CharTypeId);
                    if (charType != null)
                    {
                        return (charType.CanFly, charType.CanSwim);
                    }
                }
            }

            var mainRole = roles.FirstOrDefault(r => r.StoryRoleType == StoryRoleType.MainCharacter);
            return mainRole != null ? (mainRole.CanFly, mainRole.CanSwim) : (false, false);
        }

        private static List<Guid> ParseUnlockedEndings(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<Guid>();

            try
            {
                return JsonSerializer.Deserialize<List<Guid>>(json) ?? new List<Guid>();
            }
            catch
            {
                return new List<Guid>();
            }
        }
    }
}
