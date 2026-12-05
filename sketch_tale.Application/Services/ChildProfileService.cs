using AutoMapper;
using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services
{
    public class ChildProfileService : IChildProfileService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public ChildProfileService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<IEnumerable<ChildProfileDto>> GetAllChildProfilesAsync()
        {
            var profiles = await _unitOfWork.ChildProfileRepository.GetAllAsync();
            return _mapper.Map<IEnumerable<ChildProfileDto>>(profiles);
        }

        public async Task<ChildProfileDto?> GetByIdAsync(Guid id)
        {
            var profile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(id);
            return _mapper.Map<ChildProfileDto>(profile);
        }

        public async Task<ParentProfileDto?> GetByParentProfileIdAsync(Guid parentProfileId)
        {
            var parentProfile = await _unitOfWork.ParentProfileRepository.GetByIdWithDetailsAsync(parentProfileId);
            return _mapper.Map<ParentProfileDto>(parentProfile);
        }

        public async Task<int?> GetDailyCharacterLimitByIdAsync(Guid id)
        {
            var profile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(id);
            return profile?.DailyCharacterLimit;
        }

        public async Task<int?> GetDailyTimeLimitByIdAsync(Guid id)
        {
            var profile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(id);
            return profile?.DailyTimeLimit;
        }

        public async Task<string?> GetNickNameByIdAsync(Guid id)
        {
            var profile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(id);
            return profile?.NickName;
        }

        public async Task<string?> GetTargetAgeGroupByIdAsync(Guid id)
        {
            var profile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(id);
            return profile?.TargetAgeGroup.ToString();
        }

        public async Task<IEnumerable<EducationThemeDto>?> GetAllowedThemesByIdAsync(Guid id)
        {
            var profile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(id);
            if (profile == null) return null;
            return _mapper.Map<IEnumerable<EducationThemeDto>>(profile.AllowedThemes);
        }

        public async Task<IEnumerable<StoryTemplateDto>?> GetStoryTemplateRecommendsByIdAsync(Guid id)
        {
            var profile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(id);
            if (profile == null) return null;
            return _mapper.Map<IEnumerable<StoryTemplateDto>>(profile.StoryTemplateRecommends);
        }

        public async Task<bool> UpdateAllowedThemesAsync(Guid id, List<Guid> allowedThemeIds)
        {
            var profile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(id);
            if (profile == null) return false;

            profile.AllowedThemes.Clear();
            if (allowedThemeIds != null)
            {
                foreach (var themeId in allowedThemeIds.Distinct())
                {
                    if (themeId == Guid.Empty)
                        throw new ArgumentException("Danh sách chứa ThemeId không hợp lệ (Guid rỗng).");

                    var theme = await _unitOfWork.EducationThemeRepository.GetByIdAsync(themeId);
                    if (theme == null)
                        throw new KeyNotFoundException($"Không tìm thấy chủ đề giáo dục (EducationTheme) với Id: {themeId}");

                    profile.AllowedThemes.Add(theme);
                }
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> UpdateStoryTemplateRecommendsAsync(Guid id, List<Guid> storyTemplateRecommendIds)
        {
            var profile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(id);
            if (profile == null) return false;

            profile.StoryTemplateRecommends.Clear();
            if (storyTemplateRecommendIds != null)
            {
                foreach (var storyId in storyTemplateRecommendIds.Distinct())
                {
                    if (storyId == Guid.Empty)
                        throw new ArgumentException("Danh sách chứa StoryTemplateId không hợp lệ (Guid rỗng).");

                    var story = await _unitOfWork.StoryTemplateRepository.GetByIdAsync(storyId);
                    if (story == null)
                        throw new KeyNotFoundException($"Không tìm thấy truyện mẫu (StoryTemplate) với Id: {storyId}");

                    profile.StoryTemplateRecommends.Add(story);
                }
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> UpdateChildProfileAsync(Guid id, UpdateChildProfileDto dto)
        {
            var profile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(id);
            if (profile == null) return false;

            if (!string.IsNullOrWhiteSpace(dto.NickName))
            {
                profile.NickName = dto.NickName.Trim();
            } 

            if (dto.Gender.HasValue && profile.User != null)
            {
                profile.User.Gender = dto.Gender.Value;
            }

            if (!string.IsNullOrWhiteSpace(dto.TargetAgeGroup))
            {
                if (Enum.TryParse<TargetAgeGroup>(dto.TargetAgeGroup, true, out var ageGroup))
                {
                    profile.TargetAgeGroup = ageGroup;
                }
                else
                {
                    throw new ArgumentException($"Nhóm tuổi (TargetAgeGroup) không hợp lệ: '{dto.TargetAgeGroup}'. Các giá trị hợp lệ: {string.Join(", ", Enum.GetNames<TargetAgeGroup>())}");
                }
            }

            if (!string.IsNullOrWhiteSpace(dto.ReadingLevel))
            {
                if (Enum.TryParse<ReadingLevel>(dto.ReadingLevel, true, out var readingLevel))
                {
                    profile.ReadingLevel = readingLevel;
                }
                else
                {
                    throw new ArgumentException($"Cấp độ đọc (ReadingLevel) không hợp lệ: '{dto.ReadingLevel}'. Các giá trị hợp lệ: {string.Join(", ", Enum.GetNames<ReadingLevel>())}");
                }
            }

            int oldDailyTimeLimit = profile.DailyTimeLimit;
            int oldRemainingTimeLimit = profile.RemainingTimeLimit;
            bool isDailyTimeChanged = false;

            if (dto.DailyTimeLimit.HasValue)
            {
                if (dto.DailyTimeLimit.Value < 0)
                    throw new ArgumentException("Thời gian giới hạn mỗi ngày (DailyTimeLimit) không được âm.");

                if (dto.DailyTimeLimit.Value != oldDailyTimeLimit)
                {
                    int usedTimeToday = Math.Max(0, oldDailyTimeLimit - oldRemainingTimeLimit);
                    profile.DailyTimeLimit = dto.DailyTimeLimit.Value;
                    profile.RemainingTimeLimit = Math.Max(0, profile.DailyTimeLimit - usedTimeToday);
                    isDailyTimeChanged = true;
                }
            }

            if (dto.RemainingTimeLimit.HasValue && !isDailyTimeChanged)
            {
                if (dto.RemainingTimeLimit.Value < 0)
                    throw new ArgumentException("Thời gian còn lại (RemainingTimeLimit) không được âm.");

                profile.RemainingTimeLimit = dto.RemainingTimeLimit.Value;
            }

            int oldDailyCharacterLimit = profile.DailyCharacterLimit;
            int oldRemainingCharacterLimit = profile.RemainingCharacterLimit;
            bool isDailyCharacterChanged = false;

            if (dto.DailyCharacterLimit.HasValue)
            {
                if (dto.DailyCharacterLimit.Value < 0)
                    throw new ArgumentException("Giới hạn tạo nhân vật mỗi ngày (DailyCharacterLimit) không được âm.");

                if (dto.DailyCharacterLimit.Value != oldDailyCharacterLimit)
                {
                    int usedCharactersToday = Math.Max(0, oldDailyCharacterLimit - oldRemainingCharacterLimit);
                    profile.DailyCharacterLimit = dto.DailyCharacterLimit.Value;
                    profile.RemainingCharacterLimit = Math.Max(0, profile.DailyCharacterLimit - usedCharactersToday);
                    isDailyCharacterChanged = true;
                }
            }

            if (dto.RemainingCharacterLimit.HasValue && !isDailyCharacterChanged)
            {
                if (dto.RemainingCharacterLimit.Value < 0)
                    throw new ArgumentException("Lượt tạo nhân vật còn lại (RemainingCharacterLimit) không được âm.");

                profile.RemainingCharacterLimit = dto.RemainingCharacterLimit.Value;
            }


            await _unitOfWork.CompleteAsync();
            return true;
        }

        //cái này của system, no edit
        public async Task<int> ResetAllDailyLimitsAsync()
        {
            var profiles = await _unitOfWork.ChildProfileRepository.GetAllAsync();

            if (profiles == null || !profiles.Any()) return 0;
            int updatedCount = 0;

            foreach (var profile in profiles)
            {
                if (profile.RemainingCharacterLimit != profile.DailyCharacterLimit || profile.RemainingTimeLimit != profile.DailyTimeLimit)
                {
                    profile.RemainingCharacterLimit = profile.DailyCharacterLimit;
                    profile.RemainingTimeLimit = profile.DailyTimeLimit;
                    updatedCount++;
                }
                
            }

            if (updatedCount > 0)
            {
                await _unitOfWork.CompleteAsync();
            }

            return updatedCount;
        }
    }
}
