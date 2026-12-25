using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Helpers;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;

namespace sketch_tale.Application.Services;

public class VocabularyTemplateService : IVocabularyTemplateService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICloudinaryService? _cloudinaryService;
    private readonly IAzureTtsService? _ttsService;
    private readonly ILogger<VocabularyTemplateService>? _logger;

    public VocabularyTemplateService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICloudinaryService? cloudinaryService = null,
        IAzureTtsService? ttsService = null,
        ILogger<VocabularyTemplateService>? logger = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cloudinaryService = cloudinaryService;
        _ttsService = ttsService;
        _logger = logger;
    }

    public async Task<IEnumerable<VocabularyTemplateDto>> GetVocabsByPageAsync(Guid pageId)
    {
        var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(pageId);
        if (page == null || page.Status == sketch_tale.Domain.Enums.CommonStatus.Inactive)
        {
            throw new KeyNotFoundException($"Trang truyện với Id {pageId} không tồn tại.");
        }

        var vocabs = await _unitOfWork.VocabularyTemplateRepository.GetVocabsByPageIdAsync(pageId);
        return _mapper.Map<IEnumerable<VocabularyTemplateDto>>(vocabs);
    }

    public async Task<VocabularyTemplateDto?> GetVocabByIdAsync(Guid vocabId)
    {
        var vocab = await _unitOfWork.VocabularyTemplateRepository.GetByIdAsync(vocabId);
        if (vocab == null) return null;

        return _mapper.Map<VocabularyTemplateDto>(vocab);
    }

    public async Task<VocabularyTemplateDto> CreateVocabAsync(Guid pageId, CreateVocabularyTemplateDto dto, IFormFile? audioFile = null)
    {
        var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(pageId);
        if (page == null || page.Status == sketch_tale.Domain.Enums.CommonStatus.Inactive)
        {
            throw new KeyNotFoundException($"Trang truyện với Id {pageId} không tồn tại.");
        }

        if (string.IsNullOrWhiteSpace(dto.WordVi))
        {
            throw new ArgumentException("Từ vựng không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(dto.Meaning))
        {
            throw new ArgumentException("Nghĩa của từ vựng không được để trống.");
        }

        // Kiểm tra từ khóa hạn chế trước khi sinh TTS
        await ContentSafetyHelper.EnsureNoRestrictedKeywordsAsync(
            _unitOfWork,
            ("Từ vựng (WordVi)", dto.WordVi),
            ("Nghĩa từ vựng (Meaning)", dto.Meaning));

        var trimmedWord = dto.WordVi.Trim();

        // Kiểm tra từ vựng phải xuất hiện trong nội dung văn bản của trang (RawText)
        if (string.IsNullOrWhiteSpace(page.RawText))
        {
            throw new ArgumentException("Trang truyện chưa có nội dung văn bản (RawText), không thể tạo từ vựng.");
        }

        var normalizedRawText = page.RawText.Normalize(System.Text.NormalizationForm.FormC).Trim();
        var normalizedWord = trimmedWord.Normalize(System.Text.NormalizationForm.FormC).Trim();

        if (!normalizedRawText.Contains(normalizedWord, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Từ vựng '{trimmedWord}' phải xuất hiện trong nội dung văn bản của trang truyện.");
        }
        var existing = await _unitOfWork.VocabularyTemplateRepository.GetByPageAndWordAsync(pageId, trimmedWord);
        if (existing != null)
        {
            throw new InvalidOperationException($"Từ vựng '{trimmedWord}' đã tồn tại trên trang này.");
        }

        var entity = _mapper.Map<VocabularyTemplate>(dto);
        entity.StoryPageTemplateId = pageId;
        entity.WordVi = trimmedWord;
        entity.Meaning = dto.Meaning.Trim();
        entity.CreatedAt = DateTime.UtcNow.AddHours(7);

        // Ưu tiên file audio -> URL gửi lên -> tự động TTS (cột AudioUrlVi NOT NULL nên fallback về string.Empty, DTO map ra null)
        if (audioFile != null && _cloudinaryService != null)
        {
            entity.AudioUrlVi = await _cloudinaryService.UploadAudioAsync(audioFile, "SketchTale/vocab-audios");
        }
        else if (!string.IsNullOrWhiteSpace(dto.AudioUrl))
        {
            entity.AudioUrlVi = dto.AudioUrl.Trim();
        }
        else
        {
            var ttsUrl = await TtsAudioHelper.TryGenerateAndUploadAsync(
                _ttsService,
                _cloudinaryService,
                entity.WordVi,
                "vocab_vi",
                "SketchTale/vocab-audios",
                _logger);
            entity.AudioUrlVi = ttsUrl ?? string.Empty;
        }

        await _unitOfWork.VocabularyTemplateRepository.AddAsync(entity);
        await _unitOfWork.CompleteAsync();

        return _mapper.Map<VocabularyTemplateDto>(entity);
    }

    public async Task<bool> UpdateVocabAsync(Guid vocabId, UpdateVocabularyTemplateDto dto, IFormFile? audioFile = null)
    {
        var vocab = await _unitOfWork.VocabularyTemplateRepository.GetByIdAsync(vocabId);
        if (vocab == null) return false;

        // Kiểm tra từ khóa hạn chế trước khi sinh TTS
        await ContentSafetyHelper.EnsureNoRestrictedKeywordsAsync(
            _unitOfWork,
            ("Từ vựng (WordVi)", dto.WordVi),
            ("Nghĩa từ vựng (Meaning)", dto.Meaning));

        var oldWordVi = vocab.WordVi;
        var oldAudioUrlVi = vocab.AudioUrlVi;

        if (!string.IsNullOrWhiteSpace(dto.WordVi))
        {
            var trimmedWord = dto.WordVi.Trim();
            if (!string.Equals(vocab.WordVi, trimmedWord, StringComparison.OrdinalIgnoreCase))
            {
                var page = await _unitOfWork.StoryPageTemplateRepository.GetByIdAsync(vocab.StoryPageTemplateId);
                if (page == null)
                {
                    throw new KeyNotFoundException("Không tìm thấy trang truyện chứa từ vựng này.");
                }

                if (string.IsNullOrWhiteSpace(page.RawText))
                {
                    throw new ArgumentException("Trang truyện chưa có nội dung văn bản (RawText), không thể cập nhật từ vựng.");
                }

                var normalizedRawText = page.RawText.Normalize(System.Text.NormalizationForm.FormC).Trim();
                var normalizedWord = trimmedWord.Normalize(System.Text.NormalizationForm.FormC).Trim();

                if (!normalizedRawText.Contains(normalizedWord, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException($"Từ vựng '{trimmedWord}' phải xuất hiện trong nội dung văn bản của trang truyện.");
                }

                var existing = await _unitOfWork.VocabularyTemplateRepository.GetByPageAndWordAsync(vocab.StoryPageTemplateId, trimmedWord);
                if (existing != null && existing.Id != vocabId)
                {
                    throw new InvalidOperationException($"Từ vựng '{trimmedWord}' đã tồn tại trên trang này.");
                }
                vocab.WordVi = trimmedWord;
            }
        }

        if (!string.IsNullOrWhiteSpace(dto.Meaning))
        {
            vocab.Meaning = dto.Meaning.Trim();
        }

        var wordChanged = !string.Equals(oldWordVi?.Trim(), vocab.WordVi, StringComparison.Ordinal);

        if (audioFile != null && _cloudinaryService != null)
        {
            vocab.AudioUrlVi = await _cloudinaryService.UploadAudioAsync(audioFile, "SketchTale/vocab-audios");
        }
        else if (!string.IsNullOrWhiteSpace(dto.AudioUrl))
        {
            vocab.AudioUrlVi = dto.AudioUrl.Trim();
        }
        else if (wordChanged || string.IsNullOrWhiteSpace(oldAudioUrlVi))
        {
            var ttsUrl = await TtsAudioHelper.TryGenerateAndUploadAsync(
                _ttsService,
                _cloudinaryService,
                vocab.WordVi,
                "vocab_vi",
                "SketchTale/vocab-audios",
                _logger);
            vocab.AudioUrlVi = ttsUrl ?? string.Empty;
        }

        vocab.UpdatedAt = DateTime.UtcNow.AddHours(7);

        _unitOfWork.VocabularyTemplateRepository.Update(vocab);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> DeleteVocabAsync(Guid vocabId)
    {
        var vocab = await _unitOfWork.VocabularyTemplateRepository.GetByIdAsync(vocabId);
        if (vocab == null) return false;

        _unitOfWork.VocabularyTemplateRepository.Delete(vocab);
        await _unitOfWork.CompleteAsync();
        return true;
    }
}
