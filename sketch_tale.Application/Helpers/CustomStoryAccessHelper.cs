using Microsoft.AspNetCore.Http;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Helpers;

internal static class CustomStoryAccessHelper
{
    public static Guid GetRequiredParentId(ICurrentUserService currentUserService)
    {
        if (!Guid.TryParse(currentUserService.UserId, out var userId) || userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Không xác định được tài khoản phụ huynh đang đăng nhập.");
        }
        return userId;
    }

    public static async Task<StoryCustom> GetOwnedStoryAsync(
        IUnitOfWork unitOfWork,
        Guid storyCustomId,
        Guid parentUserId)
    {
        var story = await unitOfWork.StoryCustomRepository.GetByIdAsync(storyCustomId);
        if (story == null)
        {
            throw new KeyNotFoundException($"Truyện tùy chỉnh với Id {storyCustomId} không tồn tại.");
        }

        if (story.CreateBy != parentUserId)
        {
            throw new UnauthorizedAccessException("Bạn chỉ có thể thao tác trên truyện tùy chỉnh do chính mình tạo.");
        }

        return story;
    }

    public static async Task<StoryCustom> GetReadableStoryAsync(
        IUnitOfWork unitOfWork,
        Guid storyCustomId,
        ICurrentUserService currentUserService)
    {
        if (!Guid.TryParse(currentUserService.UserId, out var userId) || userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Không xác định được tài khoản đang đăng nhập.");
        }

        var story = await unitOfWork.StoryCustomRepository.GetByIdAsync(storyCustomId);
        if (story == null)
        {
            throw new KeyNotFoundException($"Truyện tùy chỉnh với Id {storyCustomId} không tồn tại.");
        }

        if (story.CreateBy == userId)
        {
            return story;
        }

        var child = await unitOfWork.ChildProfileRepository.GetByUserIdAsync(userId);
        if (child != null && child.ParentProfileId == story.CreateBy && story.Status == Domain.Enums.CommonStatus.Active)
        {
            return story;
        }

        throw new UnauthorizedAccessException("Bạn không có quyền xem truyện tùy chỉnh này.");
    }

    public static async Task TouchStoryAsync(
        IUnitOfWork unitOfWork,
        Guid storyCustomId,
        Guid parentUserId)
    {
        var story = await unitOfWork.StoryCustomRepository.GetByIdAsync(storyCustomId);
        if (story == null) return;

        story.UpdatedAt = DateTime.UtcNow.AddHours(7);
        story.UpdateBy = parentUserId;
        unitOfWork.StoryCustomRepository.Update(story);
    }

    public static async Task<StoryPageCustom> GetOwnedPageAsync(
        IUnitOfWork unitOfWork,
        Guid pageId,
        Guid parentUserId)
    {
        var page = await unitOfWork.StoryPageCustomRepository.GetByIdAsync(pageId);
        if (page == null)
        {
            throw new KeyNotFoundException($"Trang truyện tùy chỉnh với Id {pageId} không tồn tại.");
        }

        await GetOwnedStoryAsync(unitOfWork, page.StoryCustomId, parentUserId);
        return page;
    }

    public static async Task EnsureSufficientCreditAsync(
        IUnitOfWork unitOfWork,
        Guid parentUserId,
        StoryCustom? story = null)
    {
        // Truyện đã Active hoặc đã từng thanh toán phí CustomStory rồi thì không cần chặn lại
        if (story != null &&
            (story.Status == Domain.Enums.CommonStatus.Active ||
             await unitOfWork.CreditTransactionLogRepository.HasCustomStoryChargeAsync(parentUserId, story.Id)))
        {
            return;
        }

        var parentProfile = await unitOfWork.ParentProfileRepository.GetByIdAsync(parentUserId);
        if (parentProfile == null)
        {
            throw new KeyNotFoundException("Không tìm thấy hồ sơ phụ huynh để kiểm tra số dư credit.");
        }

        var customStoryCost = await unitOfWork.CreditCostRepository.GetCostByFeatureKeyAsync("CustomStory", 100);
        if (parentProfile.RemainingMonthlyCredit < customStoryCost)
        {
            throw new InvalidOperationException(
                $"Số dư credit không đủ (cần tối thiểu {customStoryCost} credits, hiện còn {parentProfile.RemainingMonthlyCredit} credits) để tạo/chỉnh sửa truyện tùy chỉnh.");
        }
    }

    public static async Task<string?> ResolveAudioUrlAsync(
        IFormFile? uploadedAudio,
        string? textForTts,
        string? fallbackExistingUrl,
        bool textChanged,
        IAzureTtsService ttsService,
        ICloudinaryService cloudinaryService,
        string fileNamePrefix,
        string folder)
    {
        if (uploadedAudio != null && uploadedAudio.Length > 0)
        {
            return await cloudinaryService.UploadAudioAsync(uploadedAudio, folder);
        }

        if (textChanged && !string.IsNullOrWhiteSpace(textForTts))
        {
            try
            {
                var audioBytes = await ttsService.GenerateAudioAsync(textForTts);
                if (audioBytes.Length > 0)
                {
                    return await cloudinaryService.UploadAudioAsync(
                        audioBytes,
                        $"{fileNamePrefix}_{Guid.NewGuid():N}.mp3",
                        folder);
                }
            }
            catch
            {
                // Fallback gracefully if external TTS/Cloudinary is unavailable
            }
        }

        return fallbackExistingUrl;
    }
}
