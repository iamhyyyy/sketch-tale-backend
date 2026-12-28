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

        // 1. BÉ TẠO TRUYỆN (hỗ trợ cả StoryTemplate lẫn StoryCustom của chính phụ huynh bé)
        public async Task<GeneratedStoryDto> GenerateStoryAsync(GenerateStoryRequestDto request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            var hasTemplate = request.StoryTemplateId.HasValue && request.StoryTemplateId != Guid.Empty;
            var hasCustom = request.StoryCustomId.HasValue && request.StoryCustomId != Guid.Empty;

            if (hasTemplate == hasCustom)
                throw new ArgumentException("Phải truyền đúng một trong hai: StoryTemplateId hoặc StoryCustomId.");

            var childProfileId = request.ChildProfileId ?? Guid.Empty;
            if (childProfileId == Guid.Empty && Guid.TryParse(_currentUserService.UserId, out var currentUserId))
            {
                childProfileId = currentUserId;
            }

            if (childProfileId == Guid.Empty)
                throw new ArgumentException("ChildProfileId không hợp lệ hoặc không xác định được tài khoản bé.");

            var child = await _unitOfWork.ChildProfileRepository.GetByIdAsync(childProfileId);
            if (child == null)
                throw new KeyNotFoundException("Không tìm thấy hồ sơ của bé.");

            var now = DateTime.UtcNow.AddHours(7);
            GeneratedStory generatedStory;

            if (hasCustom)
            {
                var storyCustomId = request.StoryCustomId!.Value;
                var storyCustom = await _unitOfWork.StoryCustomRepository.GetByIdAsync(storyCustomId);
                if (storyCustom == null || storyCustom.Status != CommonStatus.Active)
                    throw new KeyNotFoundException("Không tìm thấy câu chuyện tùy chỉnh hoặc truyện chưa được xuất bản.");

                if (storyCustom.CreateBy != child.ParentProfileId)
                    throw new UnauthorizedAccessException("Bé chỉ có thể đọc truyện tùy chỉnh do chính phụ huynh của mình tạo.");

                var pages = (await _unitOfWork.StoryPageCustomRepository.GetPagesByStoryIdAsync(storyCustomId)).ToList();
                if (!pages.Any())
                    throw new InvalidOperationException("Câu chuyện tùy chỉnh chưa có trang nào.");

                var startPage = pages.FirstOrDefault(p => p.IsStartPage)
                    ?? throw new InvalidOperationException("Truyện tùy chỉnh chưa cấu hình trang bắt đầu (IsStartPage).");

                generatedStory = new GeneratedStory
                {
                    ChildProfileId = childProfileId,
                    SourceType = StorySourceType.Custom,
                    StoryTemplateId = null,
                    StoryCustomId = storyCustomId,
                    LastPageTemplateId = null,
                    LastPageCustomId = startPage.Id,
                    UnlockedEndingPageIdsJson = "[]",
                    IsFavorite = false,
                    Status = GeneratedStoryStatus.InProgress,
                    LastPageRead = 0,
                    CreatedAt = now,
                    CreateBy = childProfileId
                };
            }
            else
            {
                var storyTemplateId = request.StoryTemplateId!.Value;
                var storyTemplate = await _unitOfWork.StoryTemplateRepository.GetByIdAsync(storyTemplateId);
                if (storyTemplate == null || storyTemplate.Status == CommonStatus.Inactive)
                    throw new KeyNotFoundException("Không tìm thấy câu chuyện mẫu hoặc câu chuyện chưa được kích hoạt.");

                var pages = (await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(storyTemplateId)).ToList();
                if (!pages.Any())
                    throw new InvalidOperationException("Câu chuyện chưa có trang nào.");

                var startPage = pages.FirstOrDefault(p => p.IsStartPage)
                    ?? throw new InvalidOperationException("Truyện chưa cấu hình trang bắt đầu (IsStartPage).");

                generatedStory = new GeneratedStory
                {
                    ChildProfileId = childProfileId,
                    SourceType = StorySourceType.Template,
                    StoryTemplateId = storyTemplateId,
                    StoryCustomId = null,
                    LastPageTemplateId = startPage.Id,
                    LastPageCustomId = null,
                    UnlockedEndingPageIdsJson = "[]",
                    IsFavorite = false,
                    Status = GeneratedStoryStatus.InProgress,
                    LastPageRead = 0,
                    CreatedAt = now,
                    CreateBy = childProfileId
                };
            }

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

            if (story.SourceType == StorySourceType.Custom && story.StoryCustomId.HasValue)
            {
                return await BuildCustomPageStateAsync(story, story.StoryCustomId.Value);
            }

            if (story.SourceType == StorySourceType.Template && story.StoryTemplateId.HasValue)
            {
                return await BuildTemplatePageStateAsync(story, story.StoryTemplateId.Value);
            }

            throw new InvalidOperationException("Truyện chưa xác định nguồn Template hoặc Custom.");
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

            if (story.SourceType == StorySourceType.Custom && story.StoryCustomId.HasValue)
            {
                await AdvanceCustomPageAsync(story, story.StoryCustomId.Value, request.ChoiceId);
            }
            else if (story.SourceType == StorySourceType.Template && story.StoryTemplateId.HasValue)
            {
                await AdvanceTemplatePageAsync(story, story.StoryTemplateId.Value, request.ChoiceId);
            }
            else
            {
                throw new InvalidOperationException("Truyện chưa xác định nguồn Template hoặc Custom.");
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

            if (story.SourceType == StorySourceType.Custom && story.StoryCustomId.HasValue)
            {
                var pages = await _unitOfWork.StoryPageCustomRepository.GetPagesByStoryIdAsync(story.StoryCustomId.Value);
                var startPage = pages.FirstOrDefault(p => p.IsStartPage)
                    ?? throw new InvalidOperationException("Truyện tùy chỉnh chưa cấu hình trang bắt đầu (IsStartPage).");
                story.LastPageCustomId = startPage.Id;
            }
            else if (story.SourceType == StorySourceType.Template && story.StoryTemplateId.HasValue)
            {
                var pages = await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(story.StoryTemplateId.Value);
                var startPage = pages.FirstOrDefault(p => p.IsStartPage)
                    ?? throw new InvalidOperationException("Truyện chưa cấu hình trang bắt đầu (IsStartPage).");
                story.LastPageTemplateId = startPage.Id;
            }
            else
            {
                throw new InvalidOperationException("Truyện chưa xác định nguồn Template hoặc Custom.");
            }

            story.LastPageRead = 0;
            story.Status = GeneratedStoryStatus.InProgress;
            story.UpdatedAt = DateTime.UtcNow.AddHours(7);

            _unitOfWork.GeneratedStoryRepository.Update(story);
            await _unitOfWork.CompleteAsync();

            return await GetCurrentPageAsync(generatedStoryId);
        }

        private async Task<GeneratedStoryPageStateDto> BuildTemplatePageStateAsync(GeneratedStory story, Guid storyTemplateId)
        {
            var currentPageId = story.LastPageTemplateId
                ?? (await _unitOfWork.StoryPageTemplateRepository.GetPagesByStoryIdAsync(storyTemplateId)).FirstOrDefault(p => p.IsStartPage)?.Id;

            if (!currentPageId.HasValue)
                throw new InvalidOperationException("Truyện chưa có trang hiện tại hoặc trang bắt đầu.");

            var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdWithChoicesAsync(currentPageId.Value);
            if (page == null || page.Status == CommonStatus.Inactive)
                throw new KeyNotFoundException($"Trang truyện hiện tại với ID {currentPageId.Value} không tồn tại.");

            var roles = (await _unitOfWork.StoryRoleTemplateRepository.GetRolesByStoryIdAsync(storyTemplateId)).ToList();
            var roleInfos = roles.Select(r => new RoleCapabilityInfo(r.Id, r.StoryRoleType, r.RoleName, r.CanFly, r.CanSwim, r.DefaultAssetUrl)).ToList();
            var (canFly, canSwim) = await GetMainCharacterCapabilitiesAsync(story, roleInfos, isCustom: false);

            var slots = (await _unitOfWork.CharacterSlotTemplateRepository.GetSlotsByPageIdAsync(page.Id)).ToList();
            var mappingByRole = story.UserStoryCharacterMappings
                .Where(m => m.StoryRoleTemplateId.HasValue)
                .ToDictionary(m => m.StoryRoleTemplateId!.Value, m => m);

            var slotDtos = await BuildSlotDtosAsync(
                slots.Select(s => (s.Id, s.StoryRoleTemplateId, s.PosX, s.PosY, s.Scale, s.FlipHorizontal)),
                roleInfos,
                mappingByRole);

            var choices = page.OutgoingChoices
                .Where(c => c.TargetPage == null || c.TargetPage.Status != CommonStatus.Inactive)
                .OrderBy(c => c.DisplayOrder)
                .Select(c => BuildChoiceOptionDto(c.Id, c.TargetPageId, c.ChoiceText, c.ChoiceAudioUrl, c.ChoiceIconUrl, c.DisplayOrder, c.RequiredCanFly, c.RequiredCanSwim, canFly, canSwim))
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

        private async Task<GeneratedStoryPageStateDto> BuildCustomPageStateAsync(GeneratedStory story, Guid storyCustomId)
        {
            var currentPageId = story.LastPageCustomId
                ?? (await _unitOfWork.StoryPageCustomRepository.GetPagesByStoryIdAsync(storyCustomId)).FirstOrDefault(p => p.IsStartPage)?.Id;

            if (!currentPageId.HasValue)
                throw new InvalidOperationException("Truyện tùy chỉnh chưa có trang hiện tại hoặc trang bắt đầu.");

            var page = await _unitOfWork.StoryPageCustomRepository.GetByIdWithChoicesAsync(currentPageId.Value);
            if (page == null || page.Status == CommonStatus.Inactive)
                throw new KeyNotFoundException($"Trang truyện hiện tại với ID {currentPageId.Value} không tồn tại.");

            var roles = (await _unitOfWork.StoryRoleCustomRepository.GetRolesByStoryIdAsync(storyCustomId)).ToList();
            var roleInfos = roles.Select(r => new RoleCapabilityInfo(r.Id, r.StoryRoleType, r.RoleName, r.CanFly, r.CanSwim, r.DefaultAssetUrl)).ToList();
            var (canFly, canSwim) = await GetMainCharacterCapabilitiesAsync(story, roleInfos, isCustom: true);

            var slots = (await _unitOfWork.CharacterSlotCustomRepository.GetSlotsByPageIdAsync(page.Id)).ToList();
            var mappingByRole = story.UserStoryCharacterMappings
                .Where(m => m.StoryRoleCustomId.HasValue)
                .ToDictionary(m => m.StoryRoleCustomId!.Value, m => m);

            var slotDtos = await BuildSlotDtosAsync(
                slots.Select(s => (s.Id, s.StoryRoleCustomId, s.PosX, s.PosY, s.Scale, s.FlipHorizontal)),
                roleInfos,
                mappingByRole);

            var choices = page.OutgoingChoices
                .Where(c => c.TargetPage == null || c.TargetPage.Status != CommonStatus.Inactive)
                .OrderBy(c => c.DisplayOrder)
                .Select(c => BuildChoiceOptionDto(c.Id, c.TargetPageId, c.ChoiceText, c.ChoiceAudioUrl, c.ChoiceIconUrl, c.DisplayOrder, c.RequiredCanFly, c.RequiredCanSwim, canFly, canSwim))
                .ToList();

            var quizzes = (await _unitOfWork.StoryQuizCustomRepository.GetQuizzesByPageIdAsync(page.Id)).ToList();
            var quizDtos = quizzes.Select(q => new StoryQuizTemplateDto
            {
                Id = q.Id,
                StoryPageTemplateId = q.StoryPageCustomId,
                QuestionText = q.QuestionText,
                QuestionAudioUrl = q.QuestionAudioUrl,
                QuestionPicUrl = q.QuestionPicUrl,
                OptionsJson = q.OptionsJson,
                CorrectOptionIndex = q.CorrectOptionIndex,
                Status = q.Status
            }).ToList();

            return new GeneratedStoryPageStateDto
            {
                GeneratedStoryId = story.Id,
                SourceType = story.SourceType,
                StoryTemplateId = storyCustomId,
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
                Quizzes = quizDtos
            };
        }

        private async Task AdvanceTemplatePageAsync(GeneratedStory story, Guid storyTemplateId, Guid choiceId)
        {
            if (!story.LastPageTemplateId.HasValue)
                throw new InvalidOperationException("Truyện chưa xác định trang hiện tại.");

            var currentPage = await _unitOfWork.StoryPageTemplateRepository.GetByIdWithChoicesAsync(story.LastPageTemplateId.Value);
            if (currentPage == null || currentPage.Status == CommonStatus.Inactive)
                throw new KeyNotFoundException("Trang hiện tại không tồn tại.");

            var choice = currentPage.OutgoingChoices.FirstOrDefault(c => c.Id == choiceId)
                ?? throw new InvalidOperationException("Lựa chọn không hợp lệ hoặc không thuộc trang hiện tại.");

            var roles = (await _unitOfWork.StoryRoleTemplateRepository.GetRolesByStoryIdAsync(storyTemplateId))
                .Select(r => new RoleCapabilityInfo(r.Id, r.StoryRoleType, r.RoleName, r.CanFly, r.CanSwim, r.DefaultAssetUrl))
                .ToList();
            var (canFly, canSwim) = await GetMainCharacterCapabilitiesAsync(story, roles, isCustom: false);

            ValidateChoiceCapabilities(choice.RequiredCanFly, choice.RequiredCanSwim, canFly, canSwim);

            var targetPage = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(choice.TargetPageId);
            if (targetPage == null || targetPage.Status == CommonStatus.Inactive)
                throw new InvalidOperationException("Trang đích không tồn tại hoặc đã bị ẩn.");

            story.LastPageTemplateId = targetPage.Id;
            MarkPageVisited(story, targetPage.Id, targetPage.IsEndingPage);
        }

        private async Task AdvanceCustomPageAsync(GeneratedStory story, Guid storyCustomId, Guid choiceId)
        {
            if (!story.LastPageCustomId.HasValue)
                throw new InvalidOperationException("Truyện tùy chỉnh chưa xác định trang hiện tại.");

            var currentPage = await _unitOfWork.StoryPageCustomRepository.GetByIdWithChoicesAsync(story.LastPageCustomId.Value);
            if (currentPage == null || currentPage.Status == CommonStatus.Inactive)
                throw new KeyNotFoundException("Trang hiện tại không tồn tại.");

            var choice = currentPage.OutgoingChoices.FirstOrDefault(c => c.Id == choiceId)
                ?? throw new InvalidOperationException("Lựa chọn không hợp lệ hoặc không thuộc trang hiện tại.");

            var roles = (await _unitOfWork.StoryRoleCustomRepository.GetRolesByStoryIdAsync(storyCustomId))
                .Select(r => new RoleCapabilityInfo(r.Id, r.StoryRoleType, r.RoleName, r.CanFly, r.CanSwim, r.DefaultAssetUrl))
                .ToList();
            var (canFly, canSwim) = await GetMainCharacterCapabilitiesAsync(story, roles, isCustom: true);

            ValidateChoiceCapabilities(choice.RequiredCanFly, choice.RequiredCanSwim, canFly, canSwim);

            var targetPage = await _unitOfWork.StoryPageCustomRepository.GetByIdAsync(choice.TargetPageId);
            if (targetPage == null || targetPage.Status == CommonStatus.Inactive)
                throw new InvalidOperationException("Trang đích không tồn tại hoặc đã bị ẩn.");

            story.LastPageCustomId = targetPage.Id;
            MarkPageVisited(story, targetPage.Id, targetPage.IsEndingPage);
        }

        private static void ValidateChoiceCapabilities(bool reqFly, bool reqSwim, bool canFly, bool canSwim)
        {
            if (reqFly && !canFly)
                throw new InvalidOperationException("Nhân vật chính không biết bay nên không thể chọn hướng đi này.");

            if (reqSwim && !canSwim)
                throw new InvalidOperationException("Nhân vật chính không biết bơi nên không thể chọn hướng đi này.");
        }

        private static void MarkPageVisited(GeneratedStory story, Guid targetPageId, bool isEndingPage)
        {
            story.LastPageRead += 1;
            story.UpdatedAt = DateTime.UtcNow.AddHours(7);

            if (isEndingPage)
            {
                var unlocked = ParseUnlockedEndings(story.UnlockedEndingPageIdsJson);
                if (!unlocked.Contains(targetPageId))
                {
                    unlocked.Add(targetPageId);
                    story.UnlockedEndingPageIdsJson = JsonSerializer.Serialize(unlocked);
                }
                story.Status = GeneratedStoryStatus.Completed;
            }
        }

        private async Task<List<GeneratedStorySlotDto>> BuildSlotDtosAsync(
            IEnumerable<(Guid SlotId, Guid RoleId, float PosX, float PosY, float Scale, bool FlipHorizontal)> slots,
            List<RoleCapabilityInfo> roles,
            Dictionary<Guid, UserStoryCharacterMapping> mappingByRole)
        {
            var roleDict = roles.ToDictionary(r => r.Id);
            var slotDtos = new List<GeneratedStorySlotDto>();

            foreach (var slot in slots)
            {
                roleDict.TryGetValue(slot.RoleId, out var role);
                mappingByRole.TryGetValue(slot.RoleId, out var mapping);

                Character? assignedCharacter = null;
                if (mapping != null)
                {
                    assignedCharacter = await _unitOfWork.CharacterRepository.GetByIdAsync(mapping.CharacterId);
                }

                slotDtos.Add(new GeneratedStorySlotDto
                {
                    SlotId = slot.SlotId,
                    StoryRoleTemplateId = slot.RoleId,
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

            return slotDtos;
        }

        private static GeneratedStoryChoiceOptionDto BuildChoiceOptionDto(
            Guid id,
            Guid targetPageId,
            string choiceText,
            string? choiceAudioUrl,
            string? choiceIconUrl,
            int displayOrder,
            bool requiredCanFly,
            bool requiredCanSwim,
            bool canFly,
            bool canSwim)
        {
            string? reason = null;
            if (requiredCanFly && !canFly)
                reason = "Nhân vật chính cần có khả năng bay để chọn hướng này.";
            else if (requiredCanSwim && !canSwim)
                reason = "Nhân vật chính cần có khả năng bơi để chọn hướng này.";

            return new GeneratedStoryChoiceOptionDto
            {
                Id = id,
                TargetPageId = targetPageId,
                ChoiceText = choiceText,
                ChoiceAudioUrl = choiceAudioUrl,
                ChoiceIconUrl = choiceIconUrl,
                DisplayOrder = displayOrder,
                RequiredCanFly = requiredCanFly,
                RequiredCanSwim = requiredCanSwim,
                IsAvailable = reason == null,
                UnavailableReason = reason
            };
        }

        private async Task<(bool CanFly, bool CanSwim)> GetMainCharacterCapabilitiesAsync(
            GeneratedStory story,
            List<RoleCapabilityInfo> roles,
            bool isCustom)
        {
            var mainRoleIds = roles
                .Where(r => r.StoryRoleType == StoryRoleType.MainCharacter)
                .Select(r => r.Id)
                .ToHashSet();

            var mainMapping = story.UserStoryCharacterMappings.FirstOrDefault(m =>
            {
                var roleId = isCustom ? m.StoryRoleCustomId : m.StoryRoleTemplateId;
                return roleId.HasValue && mainRoleIds.Contains(roleId.Value);
            });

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

        private sealed record RoleCapabilityInfo(
            Guid Id,
            StoryRoleType StoryRoleType,
            string RoleName,
            bool CanFly,
            bool CanSwim,
            string? DefaultAssetUrl);
    }
}
