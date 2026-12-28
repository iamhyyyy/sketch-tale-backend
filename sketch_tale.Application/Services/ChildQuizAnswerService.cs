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

namespace sketch_tale.Application.Services;

public class ChildQuizAnswerService : IChildQuizAnswerService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;

    public ChildQuizAnswerService(IUnitOfWork unitOfWork, IMapper mapper, ICurrentUserService currentUserService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    public async Task<SubmitQuizAnswerResponseDto> SubmitAnswerAsync(CreateChildQuizAnswerDto dto)
    {
        var readingLog = await _unitOfWork.ReadingLogRepository.GetByIdAsync(dto.ReadingLogId);
        if (readingLog == null)
        {
            throw new KeyNotFoundException($"Phiên đọc truyện với Id {dto.ReadingLogId} không tồn tại.");
        }

        Guid childProfileId = Guid.Empty;

        // 1. Xác thực danh tính người đang làm bài từ Token đăng nhập
        if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
        {
            var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(loggedInUserId);
            if (currentChild != null)
            {
                childProfileId = currentChild.Id;

                // Kiểm tra xem bé đang đăng nhập có đúng là người sở hữu phiên đọc này không
                if (readingLog.ChildProfileId != currentChild.Id)
                {
                    throw new UnauthorizedAccessException("Bé chỉ có thể làm bài kiểm tra trong phiên đọc truyện của chính mình!");
                }
            }
        }

        // Fallback nếu không xác định được từ token (hoặc khi dev test trực tiếp qua DTO)
        if (childProfileId == Guid.Empty)
        {
            childProfileId = dto.ChildProfileId.HasValue && dto.ChildProfileId.Value != Guid.Empty
                ? dto.ChildProfileId.Value
                : readingLog.ChildProfileId;
        }

        var requestedQuizId = dto.StoryQuizCustomId.HasValue && dto.StoryQuizCustomId != Guid.Empty
            ? dto.StoryQuizCustomId.Value
            : dto.StoryQuizTemplateId;

        StoryQuizTemplate? templateQuiz = null;
        StoryQuizCustom? customQuiz = null;

        if (dto.StoryQuizCustomId.HasValue && dto.StoryQuizCustomId != Guid.Empty)
        {
            customQuiz = await _unitOfWork.StoryQuizCustomRepository.GetByIdAsync(requestedQuizId);
        }
        else
        {
            templateQuiz = await _unitOfWork.StoryQuizTemplateRepository.GetByIdAsync(requestedQuizId);
            if (templateQuiz == null)
            {
                customQuiz = await _unitOfWork.StoryQuizCustomRepository.GetByIdAsync(requestedQuizId);
            }
        }

        if ((templateQuiz == null || templateQuiz.Status == CommonStatus.Inactive) &&
            (customQuiz == null || customQuiz.Status == CommonStatus.Inactive))
        {
            throw new KeyNotFoundException($"Câu hỏi trắc nghiệm với Id {requestedQuizId} không tồn tại hoặc đã ngừng hoạt động.");
        }

        bool isCustomQuiz = customQuiz != null;
        int correctOptionIndex = isCustomQuiz ? customQuiz!.CorrectOptionIndex : templateQuiz!.CorrectOptionIndex;

        if (dto.SelectedOptionIndex < 0)
        {
            throw new ArgumentException("Đáp án lựa chọn không hợp lệ.");
        }

        bool isCorrect = (dto.SelectedOptionIndex == correctOptionIndex);
        int score = isCorrect ? 10 : 0;

        var existingAnswer = isCustomQuiz
            ? await _unitOfWork.ChildQuizAnswerRepository.GetCustomAnswerAsync(dto.ReadingLogId, requestedQuizId)
            : await _unitOfWork.ChildQuizAnswerRepository.GetAnswerAsync(dto.ReadingLogId, requestedQuizId);
        ChildQuizAnswer answerEntity;

        if (existingAnswer != null)
        {
            existingAnswer.SelectedOptionIndex = dto.SelectedOptionIndex;
            existingAnswer.IsCorrect = isCorrect;
            existingAnswer.QuizScore = score;
            existingAnswer.ResponseTimeSeconds = dto.ResponseTimeSeconds;
            existingAnswer.UpdatedAt = DateTime.UtcNow.AddHours(7);

            _unitOfWork.ChildQuizAnswerRepository.Update(existingAnswer);
            answerEntity = existingAnswer;
        }
        else
        {
            answerEntity = new ChildQuizAnswer
            {
                ChildProfileId = childProfileId,
                ReadingLogId = dto.ReadingLogId,
                StoryQuizTemplateId = isCustomQuiz ? null : requestedQuizId,
                StoryQuizCustomId = isCustomQuiz ? requestedQuizId : null,
                SelectedOptionIndex = dto.SelectedOptionIndex,
                IsCorrect = isCorrect,
                QuizScore = score,
                ResponseTimeSeconds = dto.ResponseTimeSeconds
            };

            await _unitOfWork.ChildQuizAnswerRepository.AddAsync(answerEntity);
        }

        await _unitOfWork.CompleteAsync();

        // Tính toán tiến độ làm bài quiz sau khi nộp câu này
        int totalQuestions = await ResolveTotalQuestionsAsync(
            readingLog.GeneratedStoryId,
            dto.VisitedPageIds,
            dto.TotalQuestions);

        var allAnswers = await _unitOfWork.ChildQuizAnswerRepository.GetAnswersByReadingLogIdAsync(dto.ReadingLogId);
        int totalAnswered = allAnswers.Count();
        if (totalQuestions == 0)
        {
            totalQuestions = totalAnswered;
        }

        double completionPercentage = totalQuestions > 0
            ? Math.Round(((double)totalAnswered / totalQuestions) * 100, 1)
            : 100.0;
        bool isQuizCompleted = totalQuestions > 0 && totalAnswered >= totalQuestions;

        int totalCorrect = allAnswers.Count(a => a.IsCorrect);
        int stars = CalculateStars(isQuizCompleted, totalCorrect, totalQuestions);

        var response = _mapper.Map<SubmitQuizAnswerResponseDto>(answerEntity);
        response.StoryQuizTemplateId = requestedQuizId;
        response.CorrectOptionIndex = correctOptionIndex;
        response.CurrentAnsweredCount = totalAnswered;
        response.TotalQuestions = totalQuestions;
        response.CompletionPercentage = completionPercentage;
        response.IsQuizCompleted = isQuizCompleted;
        response.Stars = stars;

        if (isQuizCompleted)
        {
            if (stars == 3)
                response.Message = "Xuất sắc! Bé đã làm đúng tất cả các câu và đạt 3 sao! ⭐⭐⭐";
            else if (stars == 2)
                response.Message = "Bé làm giỏi lắm! Bé đã hoàn thành bài kiểm tra và đạt 2 sao! ⭐⭐";
            else
                response.Message = "Bé đã hoàn thành bài kiểm tra và nhận được 1 sao khích lệ! ⭐";
        }
        else
        {
            response.Message = isCorrect
                ? "Bé giỏi quá! Đáp án hoàn toàn chính xác! 🎉"
                : "Chưa chính xác rồi, bé hãy thử lại ở những câu hỏi tiếp theo nhé! 💪";
        }

        return response;
    }

    public async Task<ReadingQuizSetDto> GenerateQuizByVisitedPagesAsync(Guid readingLogId, GenerateReadingQuizRequestDto dto)
    {
        var readingLog = await _unitOfWork.ReadingLogRepository.GetByIdAsync(readingLogId);
        if (readingLog == null)
        {
            throw new KeyNotFoundException($"Phiên đọc truyện với Id {readingLogId} không tồn tại.");
        }

        if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
        {
            var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(loggedInUserId);
            if (currentChild != null && readingLog.ChildProfileId != currentChild.Id)
            {
                throw new UnauthorizedAccessException("Bé chỉ có thể tạo bài kiểm tra cho phiên đọc truyện của chính mình!");
            }
        }

        var distinctPageIds = (dto?.VisitedPageIds ?? new List<Guid>())
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (distinctPageIds.Count == 0)
        {
            throw new ArgumentException("Danh sách trang đã đọc (VisitedPageIds) không được để trống.");
        }

        var generatedStory = await _unitOfWork.Repository<GeneratedStory>().GetByIdAsync(readingLog.GeneratedStoryId);
        var storyId = generatedStory != null ? ResolveStoryId(generatedStory) : Guid.Empty;
        bool isCustomStory = generatedStory?.SourceType == StorySourceType.Custom;

        var questions = new List<ReadingQuizQuestionDto>();

        foreach (var pageId in distinctPageIds)
        {
            if (isCustomStory)
            {
                var page = await _unitOfWork.StoryPageCustomRepository.GetByIdAsync(pageId);
                if (page == null || page.Status == CommonStatus.Inactive) continue;
                if (storyId != Guid.Empty && page.StoryCustomId != storyId) continue;

                var pageQuizzes = await _unitOfWork.StoryQuizCustomRepository.GetQuizzesByPageIdAsync(pageId);
                foreach (var quiz in pageQuizzes.Where(q => q.Status == CommonStatus.Active))
                {
                    questions.Add(new ReadingQuizQuestionDto
                    {
                        StoryQuizTemplateId = quiz.Id,
                        StoryPageTemplateId = quiz.StoryPageCustomId,
                        IsCustomQuiz = true,
                        PageNumber = page.PageNumber,
                        QuestionText = quiz.QuestionText,
                        QuestionAudioUrl = quiz.QuestionAudioUrl,
                        QuestionPicUrl = quiz.QuestionPicUrl,
                        Options = ParseOptions(quiz.OptionsJson),
                        CorrectOptionIndex = quiz.CorrectOptionIndex
                    });
                }
            }
            else
            {
                var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(pageId);
                if (page == null || page.Status == CommonStatus.Inactive) continue;
                if (storyId != Guid.Empty && page.StoryTemplateId != storyId) continue;

                var pageQuizzes = await _unitOfWork.StoryQuizTemplateRepository.GetQuizzesByPageIdAsync(pageId);
                foreach (var quiz in pageQuizzes.Where(q => q.Status == CommonStatus.Active))
                {
                    questions.Add(new ReadingQuizQuestionDto
                    {
                        StoryQuizTemplateId = quiz.Id,
                        StoryPageTemplateId = quiz.StoryPageTemplateId,
                        IsCustomQuiz = false,
                        PageNumber = page.PageNumber,
                        QuestionText = quiz.QuestionText,
                        QuestionAudioUrl = quiz.QuestionAudioUrl,
                        QuestionPicUrl = quiz.QuestionPicUrl,
                        Options = ParseOptions(quiz.OptionsJson),
                        CorrectOptionIndex = quiz.CorrectOptionIndex
                    });
                }
            }
        }

        return new ReadingQuizSetDto
        {
            ReadingLogId = readingLog.Id,
            GeneratedStoryId = readingLog.GeneratedStoryId,
            VisitedPagesCount = distinctPageIds.Count,
            TotalQuestions = questions.Count,
            Questions = questions
        };
    }

    public async Task<ReadingLogQuizSummaryDto> GetQuizAnswersByReadingLogIdAsync(Guid readingLogId, List<Guid>? visitedPageIds = null)
    {
        var readingLog = await _unitOfWork.ReadingLogRepository.GetByIdAsync(readingLogId);
        if (readingLog == null)
        {
            throw new KeyNotFoundException($"Phiên đọc truyện với Id {readingLogId} không tồn tại.");
        }

        // Kiểm tra quyền: nếu là tài khoản bé đang đăng nhập, chỉ được xem kết quả của chính mình
        if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
        {
            var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(loggedInUserId);
            if (currentChild != null && readingLog.ChildProfileId != currentChild.Id)
            {
                throw new UnauthorizedAccessException("Bạn không có quyền xem kết quả bài kiểm tra của bé khác!");
            }
        }

        var answers = await _unitOfWork.ChildQuizAnswerRepository.GetAnswersByReadingLogIdAsync(readingLogId);
        return await BuildReadingLogSummaryAsync(
            readingLogId,
            readingLog.ChildProfileId,
            readingLog.GeneratedStoryId,
            answers.ToList(),
            visitedPageIds);
    }

    public async Task<IEnumerable<ReadingLogQuizSummaryDto>> GetQuizAnswersByChildIdAsync(Guid childProfileId)
    {
        // 1. Kiểm tra hồ sơ bé có tồn tại không
        var childProfile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(childProfileId);
        if (childProfile == null)
        {
            throw new KeyNotFoundException($"Hồ sơ bé với Id {childProfileId} không tồn tại.");
        }

        // 2. Kiểm tra quyền truy cập
        if (Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
        {
            var currentChild = await _unitOfWork.ChildProfileRepository.GetByUserIdAsync(loggedInUserId);

            if (currentChild != null)
            {
                if (currentChild.Id != childProfileId)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền xem kết quả bài kiểm tra của bé khác!");
                }
            }
            else
            {
                bool isParentOfChild = childProfile.ParentProfileId == loggedInUserId;
                if (!isParentOfChild)
                {
                    throw new UnauthorizedAccessException("Bạn không có quyền xem kết quả bài kiểm tra của bé này!");
                }
            }
        }

        // 3. Lấy tất cả câu trả lời của bé, gom nhóm theo ReadingLogId
        var allAnswers = await _unitOfWork.ChildQuizAnswerRepository.GetAnswersByChildProfileIdAsync(childProfileId);
        var groupedByReadingLog = allAnswers
            .GroupBy(a => a.ReadingLogId)
            .ToList();

        var summaries = new List<ReadingLogQuizSummaryDto>();

        foreach (var group in groupedByReadingLog)
        {
            var readingLogId = group.Key;
            var answers = group.ToList();

            var readingLog = answers.First().ReadingLog
                             ?? await _unitOfWork.ReadingLogRepository.GetByIdAsync(readingLogId);
            if (readingLog == null) continue;

            var summary = await BuildReadingLogSummaryAsync(readingLogId, readingLog.ChildProfileId, readingLog.GeneratedStoryId, answers);
            summaries.Add(summary);
        }

        return summaries;
    }

    /// <summary>
    /// Đánh giá sao theo logic:
    /// - Chưa làm hết quiz: 0 sao (không hiển thị sao nào)
    /// - Làm hết full bài và đúng hết: 3 sao
    /// - Làm hết full bài và đúng 50% - dưới 100% (khoảng 60% - 90%): 2 sao
    /// - Làm hết full bài và đúng dưới 50%: 1 sao
    /// </summary>
    private static int CalculateStars(bool isQuizCompleted, int totalCorrect, int totalQuestions)
    {
        if (!isQuizCompleted || totalQuestions <= 0)
        {
            return 0;
        }

        if (totalCorrect == totalQuestions)
        {
            return 3;
        }

        double accuracyPercentage = Math.Round(((double)totalCorrect / totalQuestions) * 100, 1);
        if (accuracyPercentage >= 50.0)
        {
            return 2;
        }

        return 1;
    }

    /// <summary>
    /// Helper dùng chung để tính toán ReadingLogQuizSummaryDto từ danh sách câu trả lời của một phiên đọc.
    /// </summary>
    private async Task<ReadingLogQuizSummaryDto> BuildReadingLogSummaryAsync(
        Guid readingLogId,
        Guid childProfileId,
        Guid generatedStoryId,
        List<ChildQuizAnswer> answers,
        List<Guid>? visitedPageIds = null)
    {
        int totalQuestions = await ResolveTotalQuestionsAsync(generatedStoryId, visitedPageIds, null);

        if (totalQuestions == 0)
            totalQuestions = answers.Count;

        int totalAnswered = answers.Count;
        int totalCorrect = answers.Count(a => a.IsCorrect);

        double completionPercentage = totalQuestions > 0
            ? Math.Round(((double)totalAnswered / totalQuestions) * 100, 1)
            : 0.0;
        double accuracyPercentage = totalAnswered > 0
            ? Math.Round(((double)totalCorrect / totalAnswered) * 100, 1)
            : 0.0;
        bool isQuizCompleted = totalQuestions > 0 && totalAnswered >= totalQuestions;

        int stars = CalculateStars(isQuizCompleted, totalCorrect, totalQuestions);

        var answersDto = answers.Select(a =>
        {
            var dto = _mapper.Map<ChildQuizAnswerDto>(a);
            if (a.StoryQuizTemplate != null)
            {
                dto.StoryQuizTemplateId = a.StoryQuizTemplate.Id;
                dto.QuestionText = a.StoryQuizTemplate.QuestionText;
                dto.QuestionAudioUrl = a.StoryQuizTemplate.QuestionAudioUrl;
                dto.QuestionPicUrl = a.StoryQuizTemplate.QuestionPicUrl;
                dto.CorrectOptionIndex = a.StoryQuizTemplate.CorrectOptionIndex;
                dto.Options = ParseOptions(a.StoryQuizTemplate.OptionsJson);
            }
            else if (a.StoryQuizCustom != null)
            {
                dto.StoryQuizTemplateId = a.StoryQuizCustom.Id;
                dto.QuestionText = a.StoryQuizCustom.QuestionText;
                dto.QuestionAudioUrl = a.StoryQuizCustom.QuestionAudioUrl;
                dto.QuestionPicUrl = a.StoryQuizCustom.QuestionPicUrl;
                dto.CorrectOptionIndex = a.StoryQuizCustom.CorrectOptionIndex;
                dto.Options = ParseOptions(a.StoryQuizCustom.OptionsJson);
            }
            return dto;
        }).ToList();

        return new ReadingLogQuizSummaryDto
        {
            ReadingLogId = readingLogId,
            ChildProfileId = childProfileId,
            TotalQuestions = totalQuestions,
            TotalAnswered = totalAnswered,
            TotalCorrectAnswers = totalCorrect,
            CompletionPercentage = completionPercentage,
            AccuracyPercentage = accuracyPercentage,
            IsQuizCompleted = isQuizCompleted,
            Stars = stars,
            Answers = answersDto
        };
    }

    private async Task<int> ResolveTotalQuestionsAsync(
        Guid generatedStoryId,
        List<Guid>? visitedPageIds,
        int? explicitTotalQuestions)
    {
        var generatedStory = await _unitOfWork.Repository<GeneratedStory>().GetByIdAsync(generatedStoryId);
        bool isCustomStory = generatedStory?.SourceType == StorySourceType.Custom;

        var distinctPageIds = (visitedPageIds ?? new List<Guid>())
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (distinctPageIds.Count > 0)
        {
            int count = 0;
            foreach (var pageId in distinctPageIds)
            {
                if (isCustomStory)
                {
                    var pageQuizzes = await _unitOfWork.StoryQuizCustomRepository.GetQuizzesByPageIdAsync(pageId);
                    count += pageQuizzes.Count(q => q.Status == CommonStatus.Active);
                }
                else
                {
                    var pageQuizzes = await _unitOfWork.StoryQuizTemplateRepository.GetQuizzesByPageIdAsync(pageId);
                    count += pageQuizzes.Count(q => q.Status == CommonStatus.Active);
                }
            }

            if (count > 0)
            {
                return count;
            }
        }

        if (explicitTotalQuestions.HasValue && explicitTotalQuestions.Value > 0)
        {
            return explicitTotalQuestions.Value;
        }

        if (generatedStory != null)
        {
            var storyId = ResolveStoryId(generatedStory);
            if (storyId != Guid.Empty)
            {
                if (isCustomStory)
                {
                    var quizzes = await _unitOfWork.StoryQuizCustomRepository.GetQuizzesByStoryIdAsync(storyId);
                    return quizzes.Count();
                }

                var tplQuizzes = await _unitOfWork.StoryQuizTemplateRepository.GetQuizzesByStoryIdAsync(storyId);
                return tplQuizzes.Count();
            }
        }

        return 0;
    }

    private static Guid ResolveStoryId(GeneratedStory generatedStory)
    {
        if (generatedStory.SourceType == StorySourceType.Template && generatedStory.StoryTemplateId.HasValue)
        {
            return generatedStory.StoryTemplateId.Value;
        }

        if (generatedStory.SourceType == StorySourceType.Custom && generatedStory.StoryCustomId.HasValue)
        {
            return generatedStory.StoryCustomId.Value;
        }

        return generatedStory.StoryTemplateId ?? generatedStory.StoryCustomId ?? Guid.Empty;
    }

    private static List<string> ParseOptions(string? optionsJson)
    {
        if (string.IsNullOrWhiteSpace(optionsJson))
        {
            return new List<string>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(optionsJson) ?? new List<string>();
        }
        catch
        {
            return new List<string>();
        }
    }
}
