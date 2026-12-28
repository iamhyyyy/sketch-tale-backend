using AutoMapper;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using System.Text.Json;

namespace sketch_tale.Application.Services
{
    public class DrawingCharacterService : IDrawingCharacterService
    {
        private const int MaxCharactersPerRequest = 5;

        private readonly IAiCharacterService _aiService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ICloudinaryService _cloudinary;
        private readonly ICurrentUserService _currentUserService;

        public DrawingCharacterService(
            IAiCharacterService aiService,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ICloudinaryService cloudinary,
            ICurrentUserService currentUserService)
        {
            _aiService = aiService;
            _unitOfWork = unitOfWork;
            _cloudinary = cloudinary;
            _mapper = mapper;
            _currentUserService = currentUserService;
        }

        public async Task<AnalyzeDrawingResponse> AnalyzeAsync(AnalyzeDrawingRequest request)
        {
            // 1. Validate dữ liệu đầu vào & lấy ChildProfileId (từ Request hoặc từ JWT Token)
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.File == null || request.File.Length == 0)
                throw new ArgumentException("Vui lòng cung cấp hình vẽ.");

            var childProfileId = request.ChildProfileId;
            if (childProfileId == Guid.Empty)
            {
                if (_currentUserService.IsInRole("parent"))
                {
                    throw new ArgumentException("Phụ huynh vui lòng chọn hồ sơ bé (ChildProfileId) trước khi tải hình vẽ.");
                }

                if (Guid.TryParse(_currentUserService.UserId, out var currentUserId))
                {
                    childProfileId = currentUserId;
                }
            }

            if (childProfileId == Guid.Empty)
                throw new ArgumentException("ChildProfileId không hợp lệ.");

            // 2. Kiểm tra quyền sở hữu hồ sơ bé, hạn mức lượt tạo trong ngày & số dư Credit của Phụ huynh
            var childProfile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(childProfileId);
            if (childProfile == null)
                throw new KeyNotFoundException("Không tìm thấy hồ sơ của bé (ChildProfile).");

            EnsureCurrentUserCanAccessChild(childProfile);

            if (childProfile.RemainingCharacterLimit <= 0)
                throw new InvalidOperationException("Bé đã hết lượt tạo nhân vật trong ngày.");

            var parentProfile = await _unitOfWork.ParentProfileRepository.GetByIdAsync(childProfile.ParentProfileId);
            if (parentProfile == null)
                throw new KeyNotFoundException("Không tìm thấy hồ sơ phụ huynh (ParentProfile).");

            var classifyCost = await _unitOfWork.CreditCostRepository.GetCostByFeatureKeyAsync("ImageClassification", 30);
            var generateCost = await _unitOfWork.CreditCostRepository.GetCostByFeatureKeyAsync("CharacterGeneration", 150);
            var minimumRequiredCredit = classifyCost + generateCost;

            if (parentProfile.RemainingMonthlyCredit < minimumRequiredCredit)
            {
                throw new InvalidOperationException(
                    $"Số dư Credit của phụ huynh không đủ (cần tối thiểu {minimumRequiredCredit} credits, hiện còn {parentProfile.RemainingMonthlyCredit} credits)."
                );
            }

            // 3. Upload ảnh lên Cloudinary
            var originalUrl = await _cloudinary.UploadImageAsync(
                request.File,
                "ChildUpload"
            );

            // 4. Tạo và lưu dòng dữ liệu trong bảng Drawing
            var drawing = new Drawing
            {
                ChildProfileId = childProfileId,
                OriginalImageUrl = originalUrl,
                DrawingType = request.DrawingType
            };

            await _unitOfWork.DrawingRepository.AddAsync(drawing);
            await _unitOfWork.CompleteAsync();

            // 5. Lấy danh sách CharType Active
            var activeCharTypes =
                await _unitOfWork.CharTypeRepository.GetActiveCharTypesAsync();

            if (activeCharTypes == null || !activeCharTypes.Any())
            {
                throw new InvalidOperationException(
                    "Hệ thống hiện không có CharType nào đang hoạt động."
                );
            }

            // 6. Mapping Entity thành DTO dành cho AI
            var allowedCharTypes =
                _mapper.Map<List<AiAllowedCharTypeDto>>(activeCharTypes);

            // 7. Gọi Gemini phân tích hình vẽ
            var aiResult = await _aiService.AnalyzeImageAsync(
                originalUrl,
                allowedCharTypes
            );

            if (aiResult == null)
            {
                throw new InvalidOperationException(
                    "AI không trả về kết quả phân tích."
                );
            }

            // 8. Trừ Credit phân loại tranh (-30 credits) & ghi CreditTransactionLog + AIUsageLog
            var creditBefore = parentProfile.RemainingMonthlyCredit;
            parentProfile.RemainingMonthlyCredit -= classifyCost;
            _unitOfWork.ParentProfileRepository.Update(parentProfile);

            await _unitOfWork.CreditTransactionLogRepository.AddAsync(new CreditTransactionLog
            {
                ParentProfileId = parentProfile.Id,
                ActionType = ActionType.Spend,
                FeatureKey = "ImageClassification",
                Amount = classifyCost,
                CreditBefore = creditBefore,
                CreditAfter = parentProfile.RemainingMonthlyCredit,
                Description = $"Phân tích hình vẽ của bé (DrawingId: {drawing.Id})"
            });

            await _unitOfWork.Repository<AIUsageLog>().AddAsync(new AIUsageLog
            {
                Provider = "GoogleGemini",
                ActionType = AIActionType.ClassifyImage,
                TokenUsed = 0,
                CostAmount = classifyCost
            });

            await _unitOfWork.CompleteAsync();

            // 9. Validate CharType IDs do AI đề xuất (chỉ giữ ID tồn tại và đang Active, tối đa 3)
            var activeCharTypesById = activeCharTypes.ToDictionary(c => c.Id);
            var suggestedTypes = MapSuggestedCharTypes(aiResult.SuggestedCharTypeIds, activeCharTypesById);

            var detectedCharacters = new List<DetectedCharacterItemDto>();
            if (aiResult.IsRecognized)
            {
                if (aiResult.DetectedCharacters.Count > 0)
                {
                    int idx = 1;
                    foreach (var dc in aiResult.DetectedCharacters)
                    {
                        detectedCharacters.Add(new DetectedCharacterItemDto
                        {
                            CharacterIndex = dc.CharacterIndex > 0 ? dc.CharacterIndex : idx,
                            Label = dc.Label,
                            StandardizedPrompt = dc.Prompt,
                            DetectedTags = dc.DetectedTags ?? new List<string>(),
                            SuggestedCharTypes = MapSuggestedCharTypes(dc.SuggestedCharTypeIds, activeCharTypesById)
                        });
                        idx++;
                    }
                }
                else
                {
                    detectedCharacters.Add(new DetectedCharacterItemDto
                    {
                        CharacterIndex = 1,
                        StandardizedPrompt = aiResult.Prompt,
                        DetectedTags = aiResult.DetectedTags ?? new List<string>(),
                        SuggestedCharTypes = suggestedTypes
                    });
                }
            }

            // 10. Trả kết quả theo đúng TH1 (HappyCase) và TH2 (BadCase)
            return new AnalyzeDrawingResponse
            {
                DrawingId = drawing.Id,
                OriginalImageUrl = originalUrl,
                IsRecognized = aiResult.IsRecognized,
                DetectedCharacterCount = detectedCharacters.Count,
                DetectedCharacters = detectedCharacters,
                StandardizedPrompt = aiResult.IsRecognized ? aiResult.Prompt : null,
                SuggestedCharTypes = suggestedTypes,
                DetectedTags = aiResult.IsRecognized ? (aiResult.DetectedTags ?? new List<string>()) : null,
                RemainingParentCredits = parentProfile.RemainingMonthlyCredit,
                RemainingDailyCharacterLimit = childProfile.RemainingCharacterLimit
            };
        }

        public async Task<GenerateCharacterResponse> GenerateAsync(GenerateCharacterRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.DrawingId == Guid.Empty)
                throw new ArgumentException("DrawingId không hợp lệ.");

            var item = new GenerateCharacterItemRequest
            {
                CharacterIndex = 1,
                CharTypeId = request.CharTypeId,
                StandardizedPrompt = request.StandardizedPrompt,
                ChildAdditionalIdea = request.ChildAdditionalIdea,
                DetectedTags = request.DetectedTags,
                IsRegenerate = request.IsRegenerate
            };

            ValidateCharacterItemInput(item);
            await ValidateRestrictedKeywordsAsync(item.ChildAdditionalIdea);

            var drawing = await _unitOfWork.DrawingRepository.GetByIdAsync(request.DrawingId)
                ?? throw new KeyNotFoundException("Không tìm thấy bức tranh vẽ gốc.");

            var childProfile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(drawing.ChildProfileId)
                ?? throw new KeyNotFoundException("Không tìm thấy hồ sơ của bé (ChildProfile).");

            EnsureCurrentUserCanAccessChild(childProfile);

            if (!request.IsRegenerate && childProfile.RemainingCharacterLimit <= 0)
                throw new InvalidOperationException("Bé đã hết lượt tạo nhân vật trong ngày.");

            var parentProfile = await _unitOfWork.ParentProfileRepository.GetByIdAsync(childProfile.ParentProfileId)
                ?? throw new KeyNotFoundException("Không tìm thấy hồ sơ phụ huynh (ParentProfile).");

            var featureKey = request.IsRegenerate ? "CharacterRegeneration" : "CharacterGeneration";
            var defaultCost = request.IsRegenerate ? 50 : 150;
            var creditCost = await _unitOfWork.CreditCostRepository.GetCostByFeatureKeyAsync(featureKey, defaultCost);

            if (parentProfile.RemainingMonthlyCredit < creditCost)
            {
                throw new InvalidOperationException(
                    $"Số dư Credit của phụ huynh không đủ để tạo nhân vật (cần {creditCost} credits, hiện còn {parentProfile.RemainingMonthlyCredit} credits)."
                );
            }

            var activeCharTypes = (await _unitOfWork.CharTypeRepository.GetActiveCharTypesAsync()).ToList();
            await ValidateResolvedCharTypesAsync(new[] { item }, activeCharTypes);

            var result = await GenerateSingleCoreAsync(
                drawing,
                childProfile,
                parentProfile,
                item,
                creditCost,
                featureKey,
                activeCharTypes,
                deductDailyLimit: !request.IsRegenerate);

            if (!result.Success)
            {
                throw new InvalidOperationException(result.ErrorMessage ?? "Hệ thống đang bận một chút, đã hoàn lại lượt tạo cho bé, bé hãy thử lại sau ít phút nhé!");
            }

            return result.Response!;
        }

        public async Task<GenerateMultipleCharactersResponse> GenerateMultipleAsync(GenerateMultipleCharactersRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.DrawingId == Guid.Empty)
                throw new ArgumentException("DrawingId không hợp lệ.");

            if (request.Characters == null || request.Characters.Count == 0)
                throw new ArgumentException("Danh sách nhân vật cần tạo không được để trống.");

            if (request.Characters.Count > MaxCharactersPerRequest)
                throw new ArgumentException($"Mỗi bức vẽ chỉ được tạo tối đa {MaxCharactersPerRequest} nhân vật trong một lần.");

            foreach (var item in request.Characters)
            {
                ValidateCharacterItemInput(item);
                await ValidateRestrictedKeywordsAsync(item.ChildAdditionalIdea);
            }

            var drawing = await _unitOfWork.DrawingRepository.GetByIdAsync(request.DrawingId)
                ?? throw new KeyNotFoundException("Không tìm thấy bức tranh vẽ gốc.");

            var childProfile = await _unitOfWork.ChildProfileRepository.GetByIdAsync(drawing.ChildProfileId)
                ?? throw new KeyNotFoundException("Không tìm thấy hồ sơ của bé (ChildProfile).");

            EnsureCurrentUserCanAccessChild(childProfile);

            var hasNewGeneration = request.Characters.Any(c => !c.IsRegenerate);
            if (hasNewGeneration && childProfile.RemainingCharacterLimit <= 0)
                throw new InvalidOperationException("Bé đã hết lượt tạo nhân vật trong ngày.");

            var parentProfile = await _unitOfWork.ParentProfileRepository.GetByIdAsync(childProfile.ParentProfileId)
                ?? throw new KeyNotFoundException("Không tìm thấy hồ sơ phụ huynh (ParentProfile).");

            var genCost = await _unitOfWork.CreditCostRepository.GetCostByFeatureKeyAsync("CharacterGeneration", 150);
            var regenCost = await _unitOfWork.CreditCostRepository.GetCostByFeatureKeyAsync("CharacterRegeneration", 50);

            int totalRequiredCredit = request.Characters.Sum(c => c.IsRegenerate ? regenCost : genCost);
            if (parentProfile.RemainingMonthlyCredit < totalRequiredCredit)
            {
                throw new InvalidOperationException(
                    $"Số dư Credit của phụ huynh không đủ để tạo {request.Characters.Count} nhân vật (cần {totalRequiredCredit} credits, hiện còn {parentProfile.RemainingMonthlyCredit} credits)."
                );
            }

            var activeCharTypes = (await _unitOfWork.CharTypeRepository.GetActiveCharTypesAsync()).ToList();
            await ValidateResolvedCharTypesAsync(request.Characters, activeCharTypes);

            var responses = new List<GenerateCharacterResponse>();
            var errors = new List<string>();
            bool dailyLimitDeductedForDrawing = false;

            foreach (var item in request.Characters)
            {
                var featureKey = item.IsRegenerate ? "CharacterRegeneration" : "CharacterGeneration";
                var cost = item.IsRegenerate ? regenCost : genCost;

                // 1 bức vẽ chỉ trừ 1 lượt tạo nhân vật trong ngày của bé, dù bức vẽ có nhiều nhân vật
                bool shouldDeductDailyLimit = !item.IsRegenerate && !dailyLimitDeductedForDrawing;

                var outcome = await GenerateSingleCoreAsync(
                    drawing,
                    childProfile,
                    parentProfile,
                    item,
                    cost,
                    featureKey,
                    activeCharTypes,
                    deductDailyLimit: shouldDeductDailyLimit);

                if (outcome.Success && outcome.Response != null)
                {
                    if (!item.IsRegenerate)
                    {
                        dailyLimitDeductedForDrawing = true;
                    }
                    responses.Add(outcome.Response);
                }
                else
                {
                    errors.Add($"Nhân vật #{item.CharacterIndex}: {outcome.ErrorMessage}");
                }
            }

            if (responses.Count == 0 && errors.Count > 0)
            {
                throw new InvalidOperationException(errors[0]);
            }

            return new GenerateMultipleCharactersResponse
            {
                DrawingId = drawing.Id,
                TotalRequested = request.Characters.Count,
                TotalSucceeded = responses.Count,
                TotalFailed = errors.Count,
                RemainingParentCredits = parentProfile.RemainingMonthlyCredit,
                RemainingDailyCharacterLimit = childProfile.RemainingCharacterLimit,
                Characters = responses,
                Errors = errors
            };
        }

        private List<AiAllowedCharTypeDto> MapSuggestedCharTypes(
            List<Guid>? suggestedIds,
            Dictionary<Guid, CharType> activeCharTypesById)
        {
            var validSuggestedIds = (suggestedIds ?? new List<Guid>())
                .Where(id => activeCharTypesById.ContainsKey(id))
                .Distinct()
                .Take(3)
                .ToList();

            return _mapper.Map<List<AiAllowedCharTypeDto>>(
                validSuggestedIds.Select(id => activeCharTypesById[id]).ToList());
        }

        private static void ValidateCharacterItemInput(GenerateCharacterItemRequest item)
        {
            var hasCharType = item.CharTypeId.HasValue && item.CharTypeId.Value != Guid.Empty;
            var hasAdditionalIdea = !string.IsNullOrWhiteSpace(item.ChildAdditionalIdea);

            if (!hasCharType && !hasAdditionalIdea)
            {
                throw new ArgumentException("Vui lòng chọn loài nhân vật hoặc nhập ý tưởng mô tả của bé.");
            }
        }

        private async Task ValidateRestrictedKeywordsAsync(string? idea)
        {
            if (string.IsNullOrWhiteSpace(idea)) return;

            var ideaNormalizedForMod = idea.Normalize(System.Text.NormalizationForm.FormC).Trim();
            var restrictedKeywords = await _unitOfWork.RestrictedKeywordRepository.GetAllAsync();

            var violatedKeyword = restrictedKeywords?.FirstOrDefault(k =>
                k.Status == CommonStatus.Active &&
                !string.IsNullOrWhiteSpace(k.Keyword) &&
                ideaNormalizedForMod.Contains(k.Keyword.Normalize(System.Text.NormalizationForm.FormC).Trim(), StringComparison.OrdinalIgnoreCase)
            );

            if (violatedKeyword != null)
            {
                throw new ArgumentException("Ý tưởng của bạn nhỏ có từ ngữ chưa phù hợp, bé hãy mô tả lại thật đáng yêu nhé!");
            }
        }

        private void EnsureCurrentUserCanAccessChild(ChildProfile childProfile)
        {
            if (!Guid.TryParse(_currentUserService.UserId, out var loggedInUserId))
                return;

            if (childProfile.Id != loggedInUserId && childProfile.ParentProfileId != loggedInUserId)
            {
                throw new UnauthorizedAccessException("Bạn không có quyền thao tác với hồ sơ của bé này.");
            }
        }

        private async Task ValidateResolvedCharTypesAsync(
            IEnumerable<GenerateCharacterItemRequest> items,
            List<CharType> activeCharTypes)
        {
            var activeById = activeCharTypes.ToDictionary(c => c.Id);

            foreach (var item in items)
            {
                if (item.CharTypeId.HasValue && item.CharTypeId.Value != Guid.Empty)
                {
                    if (!activeById.ContainsKey(item.CharTypeId.Value))
                    {
                        var existing = await _unitOfWork.CharTypeRepository.GetByIdAsync(item.CharTypeId.Value);
                        if (existing == null)
                        {
                            throw new KeyNotFoundException($"Không tìm thấy loại nhân vật (CharTypeId: {item.CharTypeId.Value}).");
                        }

                        var displayName = !string.IsNullOrWhiteSpace(existing.NameVi) ? existing.NameVi : existing.NameEn;
                        throw new ArgumentException($"Loại nhân vật '{displayName}' hiện không còn hoạt động.");
                    }
                }
                else if (activeCharTypes.Count == 0)
                {
                    throw new InvalidOperationException("Hệ thống hiện không có CharType nào đang hoạt động.");
                }
            }
        }

        private async Task<(bool Success, GenerateCharacterResponse? Response, string? ErrorMessage)> GenerateSingleCoreAsync(
            Drawing drawing,
            ChildProfile childProfile,
            ParentProfile parentProfile,
            GenerateCharacterItemRequest request,
            int creditCost,
            string featureKey,
            List<CharType> activeCharTypes,
            bool deductDailyLimit)
        {
            var hasAdditionalIdea = !string.IsNullOrWhiteSpace(request.ChildAdditionalIdea);
            Guid finalCharTypeId = request.CharTypeId ?? Guid.Empty;
            string charTypeName = string.Empty;

            if (hasAdditionalIdea && finalCharTypeId == Guid.Empty)
            {
                var ideaNormalized = request.ChildAdditionalIdea!
                    .Normalize(System.Text.NormalizationForm.FormC)
                    .Trim()
                    .ToLowerInvariant();

                var matched = activeCharTypes
                    .Where(c =>
                        (!string.IsNullOrWhiteSpace(c.NameVi) && ideaNormalized.Contains(c.NameVi.Normalize(System.Text.NormalizationForm.FormC).Trim().ToLowerInvariant())) ||
                        (!string.IsNullOrWhiteSpace(c.NameEn) && ideaNormalized.Contains(c.NameEn.Normalize(System.Text.NormalizationForm.FormC).Trim().ToLowerInvariant()))
                    )
                    .OrderByDescending(c => c.NameVi?.Length ?? 0)
                    .FirstOrDefault();

                if (matched != null)
                {
                    finalCharTypeId = matched.Id;
                    charTypeName = !string.IsNullOrWhiteSpace(matched.NameVi) ? matched.NameVi : matched.NameEn;
                }
                else
                {
                    var fallback = activeCharTypes.FirstOrDefault(c =>
                        (!string.IsNullOrWhiteSpace(c.NameVi) && c.NameVi.ToLower().Contains("giả tưởng")) ||
                        (!string.IsNullOrWhiteSpace(c.NameEn) && c.NameEn.ToLower().Contains("fantasy creature"))
                    );

                    fallback ??= activeCharTypes.FirstOrDefault(c => c.Category == CharTypeCategory.Fantasy);
                    fallback ??= activeCharTypes.FirstOrDefault();

                    if (fallback != null)
                    {
                        finalCharTypeId = fallback.Id;
                    }

                    charTypeName = "sinh vật giả tưởng";
                }
            }

            if (finalCharTypeId != Guid.Empty && string.IsNullOrWhiteSpace(charTypeName))
            {
                var selected = activeCharTypes.FirstOrDefault(c => c.Id == finalCharTypeId)
                    ?? throw new KeyNotFoundException($"Không tìm thấy loại nhân vật (CharTypeId: {finalCharTypeId}).");

                charTypeName = !string.IsNullOrWhiteSpace(selected.NameVi) ? selected.NameVi : selected.NameEn;
            }

            if (finalCharTypeId == Guid.Empty)
            {
                throw new ArgumentException("Không xác định được loại nhân vật hợp lệ.");
            }

            var visualTraits = (request.DetectedTags != null && request.DetectedTags.Any())
                ? string.Join(", ", request.DetectedTags)
                : "vibrant colors";

            const string isolationConstraint =
                "Single full-body character centered in frame, isolated on a pure solid flat white background, zero shadows, no floor, no ground. No scenery, no background elements, no landscape, no extra objects, no other characters, no humans. Clean die-cut character sticker asset style, child-safe, 2D picture book illustration.";

            string finalPrompt;
            if (hasAdditionalIdea)
            {
                var contextPrefix = !string.IsNullOrWhiteSpace(request.StandardizedPrompt)
                    ? $"Target character in sketch: {request.StandardizedPrompt.Trim()}. "
                    : string.Empty;

                finalPrompt = $"{contextPrefix}A cute 2D children's storybook character asset illustration of a single {charTypeName} based on child's idea: '{request.ChildAdditionalIdea!.Trim()}'. Visual traits: {visualTraits}. {isolationConstraint}";
            }
            else
            {
                var basePrompt = !string.IsNullOrWhiteSpace(request.StandardizedPrompt)
                    ? request.StandardizedPrompt.Trim()
                    : $"A cute 2D children's storybook character asset illustration of a single {charTypeName}";

                finalPrompt = $"{basePrompt}. Confirmed character species: a single {charTypeName}. Visual traits: {visualTraits}. {isolationConstraint}";
            }

            var detectedTagsJson = request.DetectedTags != null && request.DetectedTags.Any()
                ? JsonSerializer.Serialize(request.DetectedTags)
                : null;

            var aiCharacterGenerate = new AICharacterGenerate
            {
                ChildProfileId = drawing.ChildProfileId,
                DrawingId = drawing.Id,
                CharTypeId = finalCharTypeId,
                AIPromptUsed = finalPrompt,
                AIDetectedTagsJson = detectedTagsJson,
                AIGenStatus = AIGenStatus.Processing
            };

            await _unitOfWork.Repository<AICharacterGenerate>().AddAsync(aiCharacterGenerate);
            await _unitOfWork.CompleteAsync();

            string generatedImageUrl;
            try
            {
                generatedImageUrl = await _aiService.GenerateImageAsync(finalPrompt, drawing.OriginalImageUrl);
            }
            catch (Exception ex)
            {
                aiCharacterGenerate.AIGenStatus = AIGenStatus.Failed;
                aiCharacterGenerate.ErrorMessage = ex.Message;
                _unitOfWork.Repository<AICharacterGenerate>().Update(aiCharacterGenerate);
                await _unitOfWork.CompleteAsync();

                return (false, null, "Hệ thống đang bận một chút, đã hoàn lại lượt tạo cho bé, bé hãy thử lại sau ít phút nhé!");
            }

            aiCharacterGenerate.GenerateImageUrl = generatedImageUrl;
            aiCharacterGenerate.AIGenStatus = AIGenStatus.Success;
            _unitOfWork.Repository<AICharacterGenerate>().Update(aiCharacterGenerate);

            var characterName = hasAdditionalIdea
                ? (request.ChildAdditionalIdea!.Trim().Length > 50 ? request.ChildAdditionalIdea!.Trim().Substring(0, 50) : request.ChildAdditionalIdea!.Trim())
                : charTypeName;

            var character = new Character
            {
                ChildProfileId = drawing.ChildProfileId,
                AICharacterGenerateId = aiCharacterGenerate.Id,
                Name = characterName,
                DefaultPronoun = "Bạn nhỏ",
                FinalImageUrl = generatedImageUrl,
                Status = CharacterStatus.Preview,
                IsFavorite = false
            };
            await _unitOfWork.Repository<Character>().AddAsync(character);

            var creditBefore = parentProfile.RemainingMonthlyCredit;
            parentProfile.RemainingMonthlyCredit -= creditCost;
            _unitOfWork.ParentProfileRepository.Update(parentProfile);

            if (deductDailyLimit)
            {
                childProfile.RemainingCharacterLimit = Math.Max(0, childProfile.RemainingCharacterLimit - 1);
                _unitOfWork.ChildProfileRepository.Update(childProfile);
            }

            if (!request.IsRegenerate)
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
                var dailyLog = await _unitOfWork.ChildDailyUsageLogRepository.GetByChildAndDateAsync(childProfile.Id, today);
                if (dailyLog == null)
                {
                    dailyLog = new ChildDailyUsageLog
                    {
                        ChildProfileId = childProfile.Id,
                        LogDate = today,
                        DurationSecond = 0,
                        CharacterCreatedCount = 1,
                        StoryReadCount = 0
                    };
                    await _unitOfWork.ChildDailyUsageLogRepository.AddAsync(dailyLog);
                }
                else
                {
                    dailyLog.CharacterCreatedCount += 1;
                    _unitOfWork.ChildDailyUsageLogRepository.Update(dailyLog);
                }
            }

            await _unitOfWork.CreditTransactionLogRepository.AddAsync(new CreditTransactionLog
            {
                ParentProfileId = parentProfile.Id,
                ActionType = ActionType.Spend,
                FeatureKey = featureKey,
                Amount = creditCost,
                CreditBefore = creditBefore,
                CreditAfter = parentProfile.RemainingMonthlyCredit,
                Description = request.IsRegenerate
                    ? $"Tạo lại ảnh nhân vật '{characterName}' (DrawingId: {drawing.Id})"
                    : $"Tạo ảnh nhân vật '{characterName}' lần đầu (DrawingId: {drawing.Id})"
            });

            await _unitOfWork.Repository<AIUsageLog>().AddAsync(new AIUsageLog
            {
                Provider = "GoogleGemini",
                ActionType = AIActionType.CharacterGenerate,
                TokenUsed = 0,
                CostAmount = creditCost
            });

            await _unitOfWork.CompleteAsync();

            return (true, new GenerateCharacterResponse
            {
                AiCharacterGenerateId = aiCharacterGenerate.Id,
                CharacterId = character.Id,
                DrawingId = drawing.Id,
                CharTypeId = finalCharTypeId,
                GenerateImageUrl = generatedImageUrl,
                AiPromptUsed = finalPrompt,
                AiGenStatus = aiCharacterGenerate.AIGenStatus.ToString(),
                CharacterStatus = character.Status.ToString(),
                RemainingParentCredits = parentProfile.RemainingMonthlyCredit,
                RemainingDailyCharacterLimit = childProfile.RemainingCharacterLimit
            }, null);
        }
    }
}