using AutoMapper;
using Microsoft.AspNetCore.Http;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Helpers;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace sketch_tale.Application.Services;

public class VocabularyCustomService : IVocabularyCustomService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly IAzureTtsService _ttsService;

    public VocabularyCustomService(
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

    public async Task<IEnumerable<VocabularyCustomDto>> GetVocabsByPageAsync(Guid pageId)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, pageId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        var vocabs = await _unitOfWork.VocabularyCustomRepository.GetVocabsByPageIdAsync(pageId);
        return _mapper.Map<IEnumerable<VocabularyCustomDto>>(vocabs);
    }

    public async Task<VocabularyCustomDto?> GetByIdAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var vocab = await _unitOfWork.VocabularyCustomRepository.GetByIdAsync(id);
        if (vocab == null) return null;

        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, vocab.StoryPageCustomId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);
        return _mapper.Map<VocabularyCustomDto>(vocab);
    }

    public async Task<VocabularyCustomDto> CreateAsync(
        Guid pageId,
        CreateVocabularyCustomDto dto,
        IFormFile? audioViFile,
        IFormFile? audioEnFile)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, pageId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        var audioViUrl = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            audioViFile,
            dto.WordVi,
            string.Empty,
            textChanged: true,
            _ttsService,
            _cloudinaryService,
            "vocab_custom_vi",
            "story-custom/vocabularies") ?? string.Empty;

        var audioEnUrl = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            audioEnFile,
            dto.WordEn,
            string.Empty,
            textChanged: true,
            _ttsService,
            _cloudinaryService,
            "vocab_custom_en",
            "story-custom/vocabularies") ?? string.Empty;

        var now = DateTime.UtcNow.AddHours(7);
        var vocab = new VocabularyCustom
        {
            Id = Guid.NewGuid(),
            StoryPageCustomId = pageId,
            WordVi = dto.WordVi,
            WordEn = dto.WordEn,
            Meaning = dto.Meaning,
            IPA = dto.IPA,
            AudioUrlVi = audioViUrl,
            AudioUrlEn = audioEnUrl,
            CreatedAt = now,
            UpdatedAt = now,
            CreateBy = parentId
        };

        await _unitOfWork.VocabularyCustomRepository.AddAsync(vocab);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return _mapper.Map<VocabularyCustomDto>(vocab);
    }

    public async Task<bool> UpdateAsync(
        Guid id,
        UpdateVocabularyCustomDto dto,
        IFormFile? audioViFile,
        IFormFile? audioEnFile)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var vocab = await _unitOfWork.VocabularyCustomRepository.GetByIdAsync(id);
        if (vocab == null) return false;

        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, vocab.StoryPageCustomId, parentId);
        var story = await CustomStoryAccessHelper.GetOwnedStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await CustomStoryAccessHelper.EnsureSufficientCreditAsync(_unitOfWork, parentId, story);

        bool viChanged = !string.Equals(vocab.WordVi, dto.WordVi, StringComparison.Ordinal);
        bool enChanged = !string.Equals(vocab.WordEn, dto.WordEn, StringComparison.Ordinal);

        vocab.AudioUrlVi = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            audioViFile,
            dto.WordVi,
            vocab.AudioUrlVi,
            viChanged,
            _ttsService,
            _cloudinaryService,
            "vocab_custom_vi",
            "story-custom/vocabularies") ?? string.Empty;

        vocab.AudioUrlEn = await CustomStoryAccessHelper.ResolveAudioUrlAsync(
            audioEnFile,
            dto.WordEn,
            vocab.AudioUrlEn,
            enChanged,
            _ttsService,
            _cloudinaryService,
            "vocab_custom_en",
            "story-custom/vocabularies") ?? string.Empty;

        vocab.WordVi = dto.WordVi;
        vocab.WordEn = dto.WordEn;
        vocab.Meaning = dto.Meaning;
        vocab.IPA = dto.IPA;
        vocab.UpdatedAt = DateTime.UtcNow.AddHours(7);
        vocab.UpdateBy = parentId;

        _unitOfWork.VocabularyCustomRepository.Update(vocab);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var parentId = CustomStoryAccessHelper.GetRequiredParentId(_currentUserService);
        var vocab = await _unitOfWork.VocabularyCustomRepository.GetByIdAsync(id);
        if (vocab == null) return false;

        var page = await CustomStoryAccessHelper.GetOwnedPageAsync(_unitOfWork, vocab.StoryPageCustomId, parentId);

        _unitOfWork.VocabularyCustomRepository.Delete(vocab);
        await CustomStoryAccessHelper.TouchStoryAsync(_unitOfWork, page.StoryCustomId, parentId);
        await _unitOfWork.CompleteAsync();
        return true;
    }
}
