using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Helpers;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using System.Text.Json;

namespace sketch_tale.Application.Services;

public class StoryQuizTemplateService : IStoryQuizTemplateService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAzureTtsService? _ttsService;
    private readonly ILogger<StoryQuizTemplateService>? _logger;

    public StoryQuizTemplateService(
        IUnitOfWork unitOfWork, 
        IMapper mapper, 
        ICloudinaryService cloudinaryService,
        ICurrentUserService currentUserService,
        IAzureTtsService? ttsService = null,
        ILogger<StoryQuizTemplateService>? logger = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cloudinaryService = cloudinaryService;
        _currentUserService = currentUserService;
        _ttsService = ttsService;
        _logger = logger;
    }
    //lấy status active
    public async Task<IEnumerable<StoryQuizTemplateDto>> GetQuizzesByStoryAsync(Guid storyId)
    {
        var story = await _unitOfWork.StoryTemplateRepository.GetByIdAsync(storyId);
        if (story == null || story.Status == CommonStatus.Inactive)
        {
            throw new KeyNotFoundException($"Story template với Id {storyId} không tồn tại.");
        }

        var quizzes = await _unitOfWork.StoryQuizTemplateRepository.GetQuizzesByStoryIdAsync(storyId);
        return _mapper.Map<IEnumerable<StoryQuizTemplateDto>>(quizzes);
    }
    //Lấy All tất cả status
    public async Task<IEnumerable<StoryQuizTemplateDto>> GetAllQuizzesByStoryAsync(Guid storyId)
    {
        var quizzes = await _unitOfWork.StoryQuizTemplateRepository.GetAllQuizzesByStoryIdAsync(storyId);
        return _mapper.Map<IEnumerable<StoryQuizTemplateDto>>(quizzes);
    }

    public async Task<IEnumerable<StoryQuizTemplateDto>> GetQuizzesByPageAsync(Guid pageId)
    {
        var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(pageId);
        if (page == null || page.Status == CommonStatus.Inactive)
        {
            throw new KeyNotFoundException($"Trang truyện với Id {pageId} không tồn tại.");
        }

        var quizzes = await _unitOfWork.StoryQuizTemplateRepository.GetQuizzesByPageIdAsync(pageId);
        return _mapper.Map<IEnumerable<StoryQuizTemplateDto>>(quizzes);
    }

    public async Task<StoryQuizTemplateDto?> GetQuizByIdAsync(Guid quizId)
    {
        var quiz = await _unitOfWork.StoryQuizTemplateRepository.GetByIdAsync(quizId);
        if (quiz == null || quiz.Status == CommonStatus.Inactive) return null;

        return _mapper.Map<StoryQuizTemplateDto>(quiz);
    }

    // Quiz giờ gắn theo trang: pageId là Id của StoryPageTemplate
    public async Task<StoryQuizTemplateDto> CreateQuizAsync(Guid pageId, CreateStoryQuizTemplateDto dto, IFormFile? file = null, IFormFile? audioFile = null)
    {
        var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(pageId);
        if (page == null || page.Status == CommonStatus.Inactive)
        {
            throw new KeyNotFoundException($"Trang truyện với Id {pageId} không tồn tại.");
        }

        if (string.IsNullOrWhiteSpace(dto.QuestionText))
        {
            throw new ArgumentException("Nội dung câu hỏi không được để trống.");
        }

        if (dto.Options == null || dto.Options.Count < 2)
        {
            throw new ArgumentException("Câu hỏi trắc nghiệm cần có ít nhất 2 đáp án lựa chọn.");
        }

        if (dto.CorrectOptionIndex < 0 || dto.CorrectOptionIndex >= dto.Options.Count)
        {
            throw new ArgumentException($"Đáp án đúng (CorrectOptionIndex = {dto.CorrectOptionIndex}) không hợp lệ so với số lượng lựa chọn ({dto.Options.Count}).");
        }

        var fieldsToCheck = new List<(string FieldLabel, string? Value)>
        {
            ("Nội dung câu hỏi (QuestionText)", dto.QuestionText)
        };
        for (int i = 0; i < dto.Options.Count; i++)
        {
            fieldsToCheck.Add(($"Đáp án {i + 1}", dto.Options[i]));
        }
        await ContentSafetyHelper.EnsureNoRestrictedKeywordsAsync(_unitOfWork, fieldsToCheck.ToArray());

        var entity = _mapper.Map<StoryQuizTemplate>(dto);
        entity.Id = Guid.NewGuid();
        entity.StoryPageTemplateId = pageId;
        entity.Status = CommonStatus.Active;
        entity.OptionsJson = JsonSerializer.Serialize(dto.Options);

        if (file != null)
        {
            entity.QuestionPicUrl = await _cloudinaryService.UploadImageAsync(file, "SketchTale/quizzes");
            await SaveImageToContentManagerGalleryAsync(entity.QuestionPicUrl);
        }
        else if (!string.IsNullOrWhiteSpace(dto.QuestionPicUrl))
        {
            entity.QuestionPicUrl = dto.QuestionPicUrl.Trim();
        }

        if (audioFile != null)
        {
            entity.QuestionAudioUrl = await _cloudinaryService.UploadAudioAsync(audioFile, "SketchTale/quizz-audios");
        }
        else
        {
            entity.QuestionAudioUrl = await TtsAudioHelper.TryGenerateAndUploadAsync(
                _ttsService,
                _cloudinaryService,
                entity.QuestionText,
                "quiz_question",
                "SketchTale/quizz-audios",
                _logger);
        }
        await _unitOfWork.StoryQuizTemplateRepository.AddAsync(entity);
        await _unitOfWork.CompleteAsync();

        var resultDto = _mapper.Map<StoryQuizTemplateDto>(entity);
        resultDto.Options = dto.Options;
        return resultDto;
    }

    public async Task<bool> UpdateQuizAsync(Guid quizId, UpdateStoryQuizTemplateDto dto, IFormFile? file = null, IFormFile? audioFile = null)
    {
        var quiz = await _unitOfWork.StoryQuizTemplateRepository.GetByIdAsync(quizId);
        if (quiz == null || quiz.Status == CommonStatus.Inactive) return false;

        var fieldsToCheck = new List<(string FieldLabel, string? Value)>
        {
            ("Nội dung câu hỏi (QuestionText)", dto.QuestionText)
        };
        if (dto.Options != null)
        {
            for (int i = 0; i < dto.Options.Count; i++)
            {
                fieldsToCheck.Add(($"Đáp án {i + 1}", dto.Options[i]));
            }
        }
        await ContentSafetyHelper.EnsureNoRestrictedKeywordsAsync(_unitOfWork, fieldsToCheck.ToArray());

        var oldQuestionText = quiz.QuestionText;
        var oldQuestionAudioUrl = quiz.QuestionAudioUrl;

        if (dto.Options != null && dto.Options.Any())
        {
            if (dto.Options.Count < 2)
            {
                throw new ArgumentException("Câu hỏi trắc nghiệm cần có ít nhất 2 đáp án lựa chọn.");
            }

            if (dto.CorrectOptionIndex < 0 || dto.CorrectOptionIndex >= dto.Options.Count)
            {
                throw new ArgumentException($"Đáp án đúng (CorrectOptionIndex = {dto.CorrectOptionIndex}) không hợp lệ so với số lượng lựa chọn ({dto.Options.Count}).");
            }

            quiz.OptionsJson = JsonSerializer.Serialize(dto.Options);
            quiz.CorrectOptionIndex = dto.CorrectOptionIndex;
        }

        if (!string.IsNullOrWhiteSpace(dto.QuestionText))
        {
            quiz.QuestionText = dto.QuestionText.Trim();
        }

        var questionTextChanged = !string.Equals(oldQuestionText?.Trim(), quiz.QuestionText, StringComparison.Ordinal);

        if (audioFile != null)
        {
            quiz.QuestionAudioUrl = await _cloudinaryService.UploadAudioAsync(audioFile, "SketchTale/quizz-audios");
        }
        else if (questionTextChanged || string.IsNullOrWhiteSpace(oldQuestionAudioUrl))
        {
            quiz.QuestionAudioUrl = await TtsAudioHelper.TryGenerateAndUploadAsync(
                _ttsService,
                _cloudinaryService,
                quiz.QuestionText,
                "quiz_question",
                "SketchTale/quizz-audios",
                _logger);
        }

        if (file != null)
        {
            quiz.QuestionPicUrl = await _cloudinaryService.UploadImageAsync(file, "SketchTale/quizzes");
            await SaveImageToContentManagerGalleryAsync(quiz.QuestionPicUrl);
        }
        else if (!string.IsNullOrWhiteSpace(dto.QuestionPicUrl))
        {
            quiz.QuestionPicUrl = dto.QuestionPicUrl.Trim();
        }

        quiz.Status = dto.Status;
        quiz.UpdatedAt = DateTime.UtcNow.AddHours(7);

        _unitOfWork.StoryQuizTemplateRepository.Update(quiz);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    private async Task SaveImageToContentManagerGalleryAsync(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) || !Guid.TryParse(_currentUserService.UserId, out var cmId))
            return;

        var cmProfile = await _unitOfWork.Repository<ContentManagerProfile>().GetByIdAsync(cmId);
        if (cmProfile != null)
        {
            cmProfile.UploadImageUrl ??= new List<string>();
            if (!cmProfile.UploadImageUrl.Contains(imageUrl))
            {
                cmProfile.UploadImageUrl.Add(imageUrl);
                cmProfile.UpdatedAt = DateTime.UtcNow.AddHours(7);
                cmProfile.UpdateBy = cmId;
                _unitOfWork.Repository<ContentManagerProfile>().Update(cmProfile);
            }
        }
        else
        {
            cmProfile = new ContentManagerProfile
            {
                Id = cmId,
                UploadImageUrl = new List<string> { imageUrl },
                CreatedAt = DateTime.UtcNow.AddHours(7),
                CreateBy = cmId
            };
            await _unitOfWork.Repository<ContentManagerProfile>().AddAsync(cmProfile);
        }
    }

    public async Task<bool> DeleteQuizAsync(Guid quizId)
    {
        var quiz = await _unitOfWork.StoryQuizTemplateRepository.GetByIdAsync(quizId);
        if (quiz == null || quiz.Status == CommonStatus.Inactive) return false;

        quiz.Status = CommonStatus.Inactive;
        quiz.UpdatedAt = DateTime.UtcNow.AddHours(7);

        _unitOfWork.StoryQuizTemplateRepository.Update(quiz);
        await _unitOfWork.CompleteAsync();
        return true;
    }

   
}
