using AutoMapper;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services;

public class ChildDailyUsageLogService : IChildDailyUsageLogService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;

    public ChildDailyUsageLogService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUserService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    public async Task<ChildDailyUsageLogDto> RecordDailyUsageAsync(RecordDailyUsageDto dto)
    {
        if (dto.AddedDurationSeconds < 0)
        {
            throw new ArgumentException("Thời gian sử dụng cộng thêm không được âm.");
        }

        if (dto.AddedCharacterCreatedCount < 0)
        {
            throw new ArgumentException("Số lượng nhân vật tạo thêm không được âm.");
        }

        if (dto.AddedStoryReadCount < 0)
        {
            throw new ArgumentException("Số lượng truyện đọc thêm không được âm.");
        }

        var childProfile = await ResolveAndAuthorizeActiveChildAsync(dto.ChildProfileId);
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var targetDate = dto.LogDate ?? today;

        var dailyLog = await _unitOfWork.ChildDailyUsageLogRepository.GetByChildAndDateAsync(childProfile.Id, targetDate);
        if (dailyLog == null)
        {
            dailyLog = new ChildDailyUsageLog
            {
                ChildProfileId = childProfile.Id,
                LogDate = targetDate,
                DurationSecond = dto.AddedDurationSeconds,
                CharacterCreatedCount = dto.AddedCharacterCreatedCount,
                StoryReadCount = dto.AddedStoryReadCount
            };

            await _unitOfWork.ChildDailyUsageLogRepository.AddAsync(dailyLog);
        }
        else
        {
            dailyLog.DurationSecond += dto.AddedDurationSeconds;
            dailyLog.CharacterCreatedCount += dto.AddedCharacterCreatedCount;
            dailyLog.StoryReadCount += dto.AddedStoryReadCount;

            _unitOfWork.ChildDailyUsageLogRepository.Update(dailyLog);
        }

        // Nếu đang ghi nhận cho ngày hôm nay, đồng bộ lại RemainingTimeLimit & RemainingCharacterLimit trên ChildProfile
        if (targetDate == today)
        {
            int usedMinutesToday = (int)Math.Floor(dailyLog.DurationSecond / 60.0);
            childProfile.RemainingTimeLimit = Math.Max(0, childProfile.DailyTimeLimit - usedMinutesToday);

            if (dto.AddedCharacterCreatedCount > 0)
            {
                childProfile.RemainingCharacterLimit = Math.Max(0, childProfile.DailyCharacterLimit - dailyLog.CharacterCreatedCount);
            }

            _unitOfWork.ChildProfileRepository.Update(childProfile);
        }

        await _unitOfWork.CompleteAsync();

        var result = BuildLogDto(dailyLog, childProfile);
        result.Message = result.IsTimeLimitReached
            ? "Bé đã sử dụng hết thời gian cho phép trong ngày hôm nay rồi, bé hãy nghỉ mắt nhé! 🌙"
            : $"Đã cập nhật nhật ký hoạt động ngày {targetDate:dd/MM/yyyy} thành công.";

        return result;
    }

    public async Task<ChildDailyUsageLogDto> GetTodayUsageByChildIdAsync(Guid childProfileId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        return await GetUsageByChildAndDateAsync(childProfileId, today);
    }

    public async Task<ChildDailyUsageLogDto> GetUsageByChildAndDateAsync(Guid childProfileId, DateOnly logDate)
    {
        var childProfile = await ValidateChildAccessAsync(childProfileId);

        var dailyLog = await _unitOfWork.ChildDailyUsageLogRepository.GetByChildAndDateAsync(childProfileId, logDate);
        if (dailyLog == null)
        {
            var emptyLog = new ChildDailyUsageLog
            {
                Id = Guid.Empty,
                ChildProfileId = childProfileId,
                LogDate = logDate,
                DurationSecond = 0,
                CharacterCreatedCount = 0,
                StoryReadCount = 0
            };

            var emptyDto = BuildLogDto(emptyLog, childProfile);
            emptyDto.Message = $"Chưa có hoạt động nào trong ngày {logDate:dd/MM/yyyy}.";
            return emptyDto;
        }

        return BuildLogDto(dailyLog, childProfile);
    }

    public async Task<ChildDailyUsageSummaryDto> GetUsageSummaryByChildIdAsync(
        Guid childProfileId,
        DateOnly? fromDate = null,
        DateOnly? toDate = null)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new ArgumentException("Ngày bắt đầu (fromDate) không được lớn hơn ngày kết thúc (toDate).");
        }

        var childProfile = await ValidateChildAccessAsync(childProfileId);

        var logs = (await _unitOfWork.ChildDailyUsageLogRepository.GetByChildProfileIdAsync(childProfileId, fromDate, toDate)).ToList();
        var logDtos = logs.Select(l => BuildLogDto(l, childProfile)).ToList();

        int totalActiveDays = logDtos.Count;
        int totalDurationSeconds = logDtos.Sum(l => l.DurationSecond);
        double totalDurationMinutes = Math.Round(totalDurationSeconds / 60.0, 1);
        double averageDailyMinutes = totalActiveDays > 0
            ? Math.Round(totalDurationMinutes / totalActiveDays, 1)
            : 0.0;

        int totalCharacters = logDtos.Sum(l => l.CharacterCreatedCount);
        int totalStories = logDtos.Sum(l => l.StoryReadCount);

        return new ChildDailyUsageSummaryDto
        {
            ChildProfileId = childProfile.Id,
            ChildNickName = childProfile.NickName,
            TotalActiveDays = totalActiveDays,
            TotalDurationSeconds = totalDurationSeconds,
            TotalDurationMinutes = totalDurationMinutes,
            AverageDailyDurationMinutes = averageDailyMinutes,
            TotalCharactersCreated = totalCharacters,
            TotalStoriesRead = totalStories,
            DailyTimeLimitMinutes = childProfile.DailyTimeLimit,
            RemainingTimeLimitMinutes = childProfile.RemainingTimeLimit,
            DailyCharacterLimit = childProfile.DailyCharacterLimit,
            RemainingCharacterLimit = childProfile.RemainingCharacterLimit,
            DailyLogs = logDtos
        };
    }

    public async Task<ChildDailyUsageLogDto> ResetDailyLimitsAsync(Guid childProfileId)
    {
        var childProfile = await ValidateChildAccessAsync(childProfileId);

        childProfile.RemainingTimeLimit = childProfile.DailyTimeLimit;
        childProfile.RemainingCharacterLimit = childProfile.DailyCharacterLimit;
        _unitOfWork.ChildProfileRepository.Update(childProfile);
        await _unitOfWork.CompleteAsync();

        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var todayLog = await _unitOfWork.ChildDailyUsageLogRepository.GetByChildAndDateAsync(childProfileId, today)
                       ?? new ChildDailyUsageLog
                       {
                           Id = Guid.Empty,
                           ChildProfileId = childProfileId,
                           LogDate = today,
                           DurationSecond = 0,
                           CharacterCreatedCount = 0,
                           StoryReadCount = 0
                       };

        var dto = BuildLogDto(todayLog, childProfile);
        dto.RemainingTimeLimitMinutes = childProfile.RemainingTimeLimit;
        dto.RemainingCharacterLimit = childProfile.RemainingCharacterLimit;
        dto.IsTimeLimitReached = childProfile.RemainingTimeLimit <= 0;
        dto.IsCharacterLimitReached = childProfile.RemainingCharacterLimit <= 0;
        dto.Message = "Đã khôi phục hạn mức thời gian và lượt tạo nhân vật trong ngày cho bé thành công.";
        return dto;
    }

    private async Task<ChildProfile> ResolveAndAuthorizeActiveChildAsync(Guid? dtoChildProfileId)
    {
        if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
        {
            var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(loggedInUserId);
            if (currentChild != null)
            {
                if (dtoChildProfileId.HasValue && dtoChildProfileId.Value != Guid.Empty && dtoChildProfileId.Value != currentChild.Id)
                {
                    throw new UnauthorizedAccessException("Bé chỉ có thể cập nhật nhật ký hoạt động của chính mình!");
                }
                return currentChild;
            }
        }

        if (!dtoChildProfileId.HasValue || dtoChildProfileId.Value == Guid.Empty)
        {
            throw new ArgumentException("Không xác định được hồ sơ bé (ChildProfileId).");
        }

        return await ValidateChildAccessAsync(dtoChildProfileId.Value);
    }

    private async Task<ChildProfile> ValidateChildAccessAsync(Guid childProfileId)
    {
        var childProfile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(childProfileId);
        if (childProfile == null)
        {
            throw new KeyNotFoundException($"Hồ sơ bé với Id {childProfileId} không tồn tại.");
        }

        if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
        {
            var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(loggedInUserId);
            if (currentChild != null)
            {
                if (currentChild.Id != childProfileId)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền truy cập nhật ký sử dụng của bé khác!");
                }
            }
            else
            {
                var parentProfile = await _unitOfWork.ParentProfileRepository.GetByIdAsync(loggedInUserId);
                if (parentProfile != null && childProfile.ParentProfileId != loggedInUserId)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền truy cập nhật ký sử dụng của bé này!");
                }
            }
        }

        return childProfile;
    }

    private ChildDailyUsageLogDto BuildLogDto(ChildDailyUsageLog log, ChildProfile childProfile)
    {
        var dto = _mapper.Map<ChildDailyUsageLogDto>(log);
        dto.ChildNickName = childProfile.NickName;
        dto.DurationMinutes = Math.Round(log.DurationSecond / 60.0, 1);

        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        int usedMinutes = (int)Math.Floor(log.DurationSecond / 60.0);

        dto.DailyTimeLimitMinutes = childProfile.DailyTimeLimit;
        dto.DailyCharacterLimit = childProfile.DailyCharacterLimit;

        if (log.LogDate == today)
        {
            dto.RemainingTimeLimitMinutes = Math.Min(childProfile.RemainingTimeLimit, Math.Max(0, childProfile.DailyTimeLimit - usedMinutes));
            dto.RemainingCharacterLimit = childProfile.RemainingCharacterLimit;
        }
        else
        {
            dto.RemainingTimeLimitMinutes = Math.Max(0, childProfile.DailyTimeLimit - usedMinutes);
            dto.RemainingCharacterLimit = Math.Max(0, childProfile.DailyCharacterLimit - log.CharacterCreatedCount);
        }

        dto.IsTimeLimitReached = dto.RemainingTimeLimitMinutes <= 0;
        dto.IsCharacterLimitReached = dto.RemainingCharacterLimit <= 0;

        return dto;
    }
}
