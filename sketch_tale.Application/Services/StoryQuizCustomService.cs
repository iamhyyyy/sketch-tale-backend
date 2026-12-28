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
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services;

public class StoryQuizCustomService : IStoryQuizCustomService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly IAzureTtsService _ttsService;

    public StoryQuizCustomService(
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

    public async Task<IEnumerable<StoryQuizCustomDto>> GetQuizzesByStoryAsync(Guid storyCustomId)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, storyCustomId, parentId);

        var quizzes = await _unitOfWork.StoryQuizCustomRepository.GetQuizzesByStoryIdAsync(storyCustomId);
        return quizzes.Select(MapToDto);
    }

    public async Task<IEnumerable<StoryQuizCustomDto>> GetQuizzesByPageAsync(Guid pageId)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, pageId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        var quizzes = await _unitOfWork.StoryQuizCustomRepository.GetQuizzesByPageIdAsync(pageId);
        return quizzes.Select(MapToDto);
    }

    public async Task<StoryQuizCustomDto?> GetByIdAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var quiz = await _unitOfWork.StoryQuizCustomRepository.GetByIdAsync(id);
        if (quiz == null) return null;

        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, quiz.StoryPageCustomId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);
        return MapToDto(quiz);
    }

    public async Task<StoryQuizCustomDto> CreateAsync(
        Guid pageId,
        CreateStoryQuizCustomDto dto,
        IFormFile? audioFile,
        IFormFile? picFile)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, pageId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        if (dto.Options == null || dto.Options.Count < 2)
        {
            throw new ArgumentException("Câu hỏi trắc nghiệm phải có ít nhất 2 lựa chọn.");
        }

        if (dto.CorrectOptionIndex < 0 || dto.CorrectOptionIndex >= dto.Options.Count)
        {
            throw new ArgumentException("CorrectOptionIndex nằm ngoài phạm vi danh sách đáp án.");
        }

        var audioUrl = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            audioFile,
            dto.QuestionText,
            null,
            textChanged: true,
            _ttsService,
            _cloudinaryService,
            "quiz_custom",
            "story-custom/quizzes");

        var picUrl = picFile != null && picFile.Length > 0
            ? await _cloudinaryService.UploadImageAsync(picFile, "story-custom/quiz-images")
            : null;

        var now = DateTime.UtcNow.AddHours(7);
        var quiz = new StoryQuizCustom
        {
            Id = Guid.NewGuid(),
            StoryPageCustomId = pageId,
            QuestionText = dto.QuestionText,
            QuestionAudioUrl = audioUrl,
            QuestionPicUrl = picUrl,
            OptionsJson = JsonSerializer.Serialize(dto.Options),
            CorrectOptionIndex = dto.CorrectOptionIndex,
            Status = CommonStatus.Active,
            CreatedAt = now,
            UpdatedAt = now,
            CreateBy = parentId
        };

        await _unitOfWork.StoryQuizCustomRepository.AddAsync(quiz);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return MapToDto(quiz);
    }

    public async Task<bool> UpdateAsync(
        Guid id,
        UpdateStoryQuizCustomDto dto,
        IFormFile? audioFile,
        IFormFile? picFile)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var quiz = await _unitOfWork.StoryQuizCustomRepository.GetByIdAsync(id);
        if (quiz == null) return false;

        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, quiz.StoryPageCustomId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        if (dto.Options == null || dto.Options.Count < 2)
        {
            throw new ArgumentException("Câu hỏi trắc nghiệm phải có ít nhất 2 lựa chọn.");
        }

        if (dto.CorrectOptionIndex < 0 || dto.CorrectOptionIndex >= dto.Options.Count)
        {
            throw new ArgumentException("CorrectOptionIndex nằm ngoài phạm vi danh sách đáp án.");
        }

        bool textChanged = !string.Equals(quiz.QuestionText, dto.QuestionText, StringComparison.Ordinal);

        quiz.QuestionAudioUrl = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            audioFile,
            dto.QuestionText,
            quiz.QuestionAudioUrl,
            textChanged,
            _ttsService,
            _cloudinaryService,
            "quiz_custom",
            "story-custom/quizzes");

        if (picFile != null && picFile.Length > 0)
        {
            quiz.QuestionPicUrl = await _cloudinaryService.UploadImageAsync(picFile, "story-custom/quiz-images");
        }

        quiz.QuestionText = dto.QuestionText;
        quiz.OptionsJson = JsonSerializer.Serialize(dto.Options);
        quiz.CorrectOptionIndex = dto.CorrectOptionIndex;
        quiz.Status = dto.Status;
        quiz.UpdatedAt = DateTime.UtcNow.AddHours(7);
        quiz.UpdateBy = parentId;

        _unitOfWork.StoryQuizCustomRepository.Update(quiz);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var quiz = await _unitOfWork.StoryQuizCustomRepository.GetByIdAsync(id);
        if (quiz == null) return false;

        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, quiz.StoryPageCustomId, parentId);

        quiz.Status = CommonStatus.Inactive;
        quiz.UpdatedAt = DateTime.UtcNow.AddHours(7);
        quiz.UpdateBy = parentId;

        _unitOfWork.StoryQuizCustomRepository.Update(quiz);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    private StoryQuizCustomDto MapToDto(StoryQuizCustom quiz)
    {
        var dto = _mapper.Map<StoryQuizCustomDto>(quiz);
        if (!string.IsNullOrWhiteSpace(quiz.OptionsJson))
        {
            try
            {
                dto.Options = JsonSerializer.Deserialize<List<string>>(quiz.OptionsJson) ?? new List<string>();
            }
            catch
            {
                dto.Options = new List<string>();
            }
        }
        return dto;
    }
}
