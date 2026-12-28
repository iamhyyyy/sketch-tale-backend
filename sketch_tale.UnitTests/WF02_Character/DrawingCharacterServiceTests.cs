using AutoMapper;
using Microsoft.AspNetCore.Http;
using Moq;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Application.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using sketch_tale.Domain.Interfaces;

namespace sketch_tale.UnitTests.WF02_Character
{
    public class DrawingCharacterServiceTests
    {
        private readonly Mock<IAiCharacterService> _mockAiService;
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ICloudinaryService> _mockCloudinary;
        private readonly Mock<ICurrentUserService> _mockCurrentUser;

        private readonly Mock<IChildProfileRepository> _mockChildRepo;
        private readonly Mock<IParentProfileRepository> _mockParentRepo;
        private readonly Mock<ICreditCostRepository> _mockCreditCostRepo;
        private readonly Mock<IDrawingRepository> _mockDrawingRepo;
        private readonly Mock<ICharTypeRepository> _mockCharTypeRepo;
        private readonly Mock<ICreditTransactionLogRepository> _mockCreditLogRepo;
        private readonly Mock<IRestrictedKeywordRepository> _mockRestrictedKeywordRepo;
        private readonly Mock<IChildDailyUsageLogRepository> _mockDailyUsageRepo;
        private readonly Mock<IGenericRepository<AIUsageLog>> _mockAiUsageLogRepo;
        private readonly Mock<IGenericRepository<AICharacterGenerate>> _mockAiCharGenRepo;
        private readonly Mock<IGenericRepository<Character>> _mockGenericCharRepo;

        private readonly DrawingCharacterService _service;

        public DrawingCharacterServiceTests()
        {
            _mockAiService = new Mock<IAiCharacterService>();
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockMapper = new Mock<IMapper>();
            _mockCloudinary = new Mock<ICloudinaryService>();
            _mockCurrentUser = new Mock<ICurrentUserService>();

            _mockChildRepo = new Mock<IChildProfileRepository>();
            _mockParentRepo = new Mock<IParentProfileRepository>();
            _mockCreditCostRepo = new Mock<ICreditCostRepository>();
            _mockDrawingRepo = new Mock<IDrawingRepository>();
            _mockCharTypeRepo = new Mock<ICharTypeRepository>();
            _mockCreditLogRepo = new Mock<ICreditTransactionLogRepository>();
            _mockRestrictedKeywordRepo = new Mock<IRestrictedKeywordRepository>();
            _mockDailyUsageRepo = new Mock<IChildDailyUsageLogRepository>();
            _mockAiUsageLogRepo = new Mock<IGenericRepository<AIUsageLog>>();
            _mockAiCharGenRepo = new Mock<IGenericRepository<AICharacterGenerate>>();
            _mockGenericCharRepo = new Mock<IGenericRepository<Character>>();

            _mockUnitOfWork.Setup(u => u.ChildProfileRepository).Returns(_mockChildRepo.Object);
            _mockUnitOfWork.Setup(u => u.ParentProfileRepository).Returns(_mockParentRepo.Object);
            _mockUnitOfWork.Setup(u => u.CreditCostRepository).Returns(_mockCreditCostRepo.Object);
            _mockUnitOfWork.Setup(u => u.DrawingRepository).Returns(_mockDrawingRepo.Object);
            _mockUnitOfWork.Setup(u => u.CharTypeRepository).Returns(_mockCharTypeRepo.Object);
            _mockUnitOfWork.Setup(u => u.CreditTransactionLogRepository).Returns(_mockCreditLogRepo.Object);
            _mockUnitOfWork.Setup(u => u.RestrictedKeywordRepository).Returns(_mockRestrictedKeywordRepo.Object);
            _mockUnitOfWork.Setup(u => u.ChildDailyUsageLogRepository).Returns(_mockDailyUsageRepo.Object);
            _mockUnitOfWork.Setup(u => u.Repository<AIUsageLog>()).Returns(_mockAiUsageLogRepo.Object);
            _mockUnitOfWork.Setup(u => u.Repository<AICharacterGenerate>()).Returns(_mockAiCharGenRepo.Object);
            _mockUnitOfWork.Setup(u => u.Repository<Character>()).Returns(_mockGenericCharRepo.Object);

            _service = new DrawingCharacterService(
                _mockAiService.Object,
                _mockUnitOfWork.Object,
                _mockMapper.Object,
                _mockCloudinary.Object,
                _mockCurrentUser.Object
            );
        }

        private static IFormFile CreateFakeImageFile(string fileName = "sketch.png", long length = 1024)
        {
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns(fileName);
            mockFile.Setup(f => f.Length).Returns(length);
            return mockFile.Object;
        }


        [Fact]
        public async Task TC_F01_01_AnalyzeAsync_ValidSketch_ReturnsRecognizedTypesAndDeductsCredit()
        {
            // Arrange
            var childId = Guid.NewGuid();
            var parentId = Guid.NewGuid();
            var catTypeId = Guid.NewGuid();
            var dogTypeId = Guid.NewGuid();

            var child = new ChildProfile
            {
                Id = childId,
                ParentProfileId = parentId,
                RemainingCharacterLimit = 3
            };
            var parent = new ParentProfile
            {
                Id = parentId,
                RemainingMonthlyCredit = 500
            };
            var activeCharTypes = new List<CharType>
            {
                new CharType { Id = catTypeId, NameVi = "Mèo", NameEn = "Cat", Category = CharTypeCategory.Animal },
                new CharType { Id = dogTypeId, NameVi = "Chó", NameEn = "Dog", Category = CharTypeCategory.Animal }
            };
            var mappedAllowedTypes = new List<AiAllowedCharTypeDto>
            {
                new AiAllowedCharTypeDto { Id = catTypeId, NameVi = "Mèo", NameEn = "Cat" },
                new AiAllowedCharTypeDto { Id = dogTypeId, NameVi = "Chó", NameEn = "Dog" }
            };

            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(child);
            _mockParentRepo.Setup(r => r.GetByIdAsync(parentId)).ReturnsAsync(parent);
            _mockCreditCostRepo.Setup(r => r.GetCostByFeatureKeyAsync("ImageClassification", 30)).ReturnsAsync(30);
            _mockCreditCostRepo.Setup(r => r.GetCostByFeatureKeyAsync("CharacterGeneration", 150)).ReturnsAsync(150);
            _mockCloudinary.Setup(c => c.UploadImageAsync(It.IsAny<IFormFile>(), "ChildUpload"))
                .ReturnsAsync("https://res.cloudinary.com/demo/sketch.png");
            _mockCharTypeRepo.Setup(r => r.GetActiveCharTypesAsync()).ReturnsAsync(activeCharTypes);

            _mockMapper.Setup(m => m.Map<List<AiAllowedCharTypeDto>>(It.IsAny<object>()))
                .Returns(mappedAllowedTypes);

            _mockAiService.Setup(ai => ai.AnalyzeImageAsync(
                    "https://res.cloudinary.com/demo/sketch.png",
                    It.IsAny<List<AiAllowedCharTypeDto>>()))
                .ReturnsAsync(new AiAnalyzeResultDto
                {
                    IsRecognized = true,
                    Prompt = "A cute cartoon cat drawing",
                    DetectedTags = new List<string> { "orange", "cute" },
                    SuggestedCharTypeIds = new List<Guid> { catTypeId, dogTypeId }
                });

            var request = new AnalyzeDrawingRequest
            {
                ChildProfileId = childId,
                DrawingType = DrawingType.Uploaded,
                File = CreateFakeImageFile()
            };

            // Act
            var response = await _service.AnalyzeAsync(request);

            // Assert
            Assert.NotNull(response);
            Assert.True(response.IsRecognized);
            Assert.Equal("https://res.cloudinary.com/demo/sketch.png", response.OriginalImageUrl);
            Assert.Equal(2, response.SuggestedCharTypes.Count);
            Assert.Equal(470, response.RemainingParentCredits); // 500 - 30 = 470
            Assert.Equal(470, parent.RemainingMonthlyCredit);
            Assert.Equal(3, response.RemainingDailyCharacterLimit);

            _mockDrawingRepo.Verify(r => r.AddAsync(It.IsAny<Drawing>()), Times.Once);
            _mockCreditLogRepo.Verify(r => r.AddAsync(It.Is<CreditTransactionLog>(l => l.Amount == 30 && l.ActionType == ActionType.Spend)), Times.Once);
            _mockAiUsageLogRepo.Verify(r => r.AddAsync(It.Is<AIUsageLog>(l => l.ActionType == AIActionType.ClassifyImage)), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Exactly(2));
        }

        [Fact]
        public async Task TC_F01_02_AnalyzeAsync_InsufficientParentCredits_ThrowsInvalidOperationException()
        {
            // Arrange: Phụ huynh chỉ còn 100 credits (< tối thiểu 30 + 150 = 180)
            var childId = Guid.NewGuid();
            var parentId = Guid.NewGuid();

            _mockChildRepo.Setup(r => r.GetByIdAsync(childId))
                .ReturnsAsync(new ChildProfile { Id = childId, ParentProfileId = parentId, RemainingCharacterLimit = 2 });
            _mockParentRepo.Setup(r => r.GetByIdAsync(parentId))
                .ReturnsAsync(new ParentProfile { Id = parentId, RemainingMonthlyCredit = 100 });
            _mockCreditCostRepo.Setup(r => r.GetCostByFeatureKeyAsync("ImageClassification", 30)).ReturnsAsync(30);
            _mockCreditCostRepo.Setup(r => r.GetCostByFeatureKeyAsync("CharacterGeneration", 150)).ReturnsAsync(150);

            var request = new AnalyzeDrawingRequest
            {
                ChildProfileId = childId,
                DrawingType = DrawingType.Canvas,
                File = CreateFakeImageFile()
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.AnalyzeAsync(request));
            Assert.Contains("Credit", ex.Message);

            // Không được upload ảnh hay gọi AI khi thiếu credit
            _mockCloudinary.Verify(c => c.UploadImageAsync(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
            _mockAiService.Verify(ai => ai.AnalyzeImageAsync(It.IsAny<string>(), It.IsAny<List<AiAllowedCharTypeDto>>()), Times.Never);
        }

        [Fact]
        public async Task TC_F01_03_AnalyzeAsync_DailyCharacterLimitReached_ThrowsInvalidOperationException()
        {
            // Arrange: Bé đã hết lượt tạo nhân vật trong ngày (RemainingCharacterLimit = 0)
            var childId = Guid.NewGuid();
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId))
                .ReturnsAsync(new ChildProfile { Id = childId, ParentProfileId = Guid.NewGuid(), RemainingCharacterLimit = 0 });

            var request = new AnalyzeDrawingRequest
            {
                ChildProfileId = childId,
                DrawingType = DrawingType.Uploaded,
                File = CreateFakeImageFile()
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.AnalyzeAsync(request));
            Assert.Contains("hết lượt tạo nhân vật", ex.Message);
        }

        [Fact]
        public async Task TC_F01_04_AnalyzeAsync_MissingImageFile_ThrowsArgumentException()
        {
            // Arrange: Không đính kèm file ảnh
            var request = new AnalyzeDrawingRequest
            {
                ChildProfileId = Guid.NewGuid(),
                DrawingType = DrawingType.Uploaded,
                File = null!
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.AnalyzeAsync(request));
            Assert.Contains("hình vẽ", ex.Message);
        }

        [Fact]
        public async Task TC_F02_01_GenerateAsync_ValidRequest_CreatesCharacterInPreviewAndDeductsQuota()
        {
            // Arrange
            var drawingId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var parentId = Guid.NewGuid();
            var charTypeId = Guid.NewGuid();

            var drawing = new Drawing
            {
                Id = drawingId,
                ChildProfileId = childId,
                OriginalImageUrl = "https://res.cloudinary.com/demo/original.png"
            };
            var child = new ChildProfile
            {
                Id = childId,
                ParentProfileId = parentId,
                RemainingCharacterLimit = 2
            };
            var parent = new ParentProfile
            {
                Id = parentId,
                RemainingMonthlyCredit = 500
            };
            var activeCharTypes = new List<CharType>
            {
                new CharType { Id = charTypeId, NameVi = "Chú Mèo", NameEn = "Cat", Category = CharTypeCategory.Animal }
            };

            _mockDrawingRepo.Setup(r => r.GetByIdAsync(drawingId)).ReturnsAsync(drawing);
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(child);
            _mockParentRepo.Setup(r => r.GetByIdAsync(parentId)).ReturnsAsync(parent);
            _mockCreditCostRepo.Setup(r => r.GetCostByFeatureKeyAsync("CharacterGeneration", 150)).ReturnsAsync(150);
            _mockCharTypeRepo.Setup(r => r.GetActiveCharTypesAsync()).ReturnsAsync(activeCharTypes);
            _mockDailyUsageRepo.Setup(r => r.GetByChildAndDateAsync(childId, It.IsAny<DateOnly>()))
                .ReturnsAsync((ChildDailyUsageLog?)null);

            _mockAiService.Setup(ai => ai.GenerateImageAsync(It.IsAny<string>(), drawing.OriginalImageUrl))
                .ReturnsAsync("https://res.cloudinary.com/demo/generated_cat.png");

            var request = new GenerateCharacterRequest
            {
                DrawingId = drawingId,
                CharTypeId = charTypeId,
                StandardizedPrompt = "Cute orange cat",
                DetectedTags = new List<string> { "orange", "happy" },
                IsRegenerate = false
            };

            // Act
            var response = await _service.GenerateAsync(request);

            // Assert
            Assert.NotNull(response);
            Assert.Equal("Success", response.AiGenStatus);
            Assert.Equal("Preview", response.CharacterStatus);
            Assert.Equal("https://res.cloudinary.com/demo/generated_cat.png", response.GenerateImageUrl);
            Assert.Equal(350, response.RemainingParentCredits);       // 500 - 150 = 350
            Assert.Equal(1, response.RemainingDailyCharacterLimit);   // 2 - 1 = 1

            _mockGenericCharRepo.Verify(r => r.AddAsync(It.Is<Character>(c => c.Status == CharacterStatus.Preview)), Times.Once);
            _mockDailyUsageRepo.Verify(r => r.AddAsync(It.Is<ChildDailyUsageLog>(d => d.CharacterCreatedCount == 1)), Times.Once);
            _mockCreditLogRepo.Verify(r => r.AddAsync(It.Is<CreditTransactionLog>(l => l.Amount == 150)), Times.Once);
        }

        [Fact]
        public async Task TC_F02_02_GenerateAsync_RestrictedKeywordInIdea_ThrowsArgumentException()
        {
            // Arrange: Bé nhập ý tưởng chứa từ khóa cấm trong danh sách RestrictedKeywords (DS-02b)
            _mockRestrictedKeywordRepo.Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<RestrictedKeyword>
                {
                    new RestrictedKeyword { Id = Guid.NewGuid(), Keyword = "bạo lực", Status = CommonStatus.Active }
                });

            var request = new GenerateCharacterRequest
            {
                DrawingId = Guid.NewGuid(),
                ChildAdditionalIdea = "con quái vật bạo lực đánh nhau"
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.GenerateAsync(request));
            Assert.Contains("từ ngữ chưa phù hợp", ex.Message);

            // Không được gọi AI sinh ảnh khi vi phạm kiểm duyệt từ khóa
            _mockAiService.Verify(ai => ai.GenerateImageAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task TC_F02_03_GenerateAsync_AiGenerationFails_MarksFailedAndPreservesCreditsAndLimit()
        {
            // Arrange: Giả lập AI bị lỗi timeout (Kiểm tra rollback bảo toàn credit & lượt tạo - NFR-04)
            var drawingId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var parentId = Guid.NewGuid();
            var charTypeId = Guid.NewGuid();

            var drawing = new Drawing { Id = drawingId, ChildProfileId = childId, OriginalImageUrl = "https://demo/orig.png" };
            var child = new ChildProfile { Id = childId, ParentProfileId = parentId, RemainingCharacterLimit = 2 };
            var parent = new ParentProfile { Id = parentId, RemainingMonthlyCredit = 500 };

            _mockDrawingRepo.Setup(r => r.GetByIdAsync(drawingId)).ReturnsAsync(drawing);
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(child);
            _mockParentRepo.Setup(r => r.GetByIdAsync(parentId)).ReturnsAsync(parent);
            _mockCreditCostRepo.Setup(r => r.GetCostByFeatureKeyAsync("CharacterGeneration", 150)).ReturnsAsync(150);
            _mockCharTypeRepo.Setup(r => r.GetActiveCharTypesAsync())
                .ReturnsAsync(new List<CharType> { new CharType { Id = charTypeId, NameVi = "Rồng", NameEn = "Dragon" } });

            _mockAiService.Setup(ai => ai.GenerateImageAsync(It.IsAny<string>(), drawing.OriginalImageUrl))
                .ThrowsAsync(new HttpRequestException("Gemini API Timeout"));

            var request = new GenerateCharacterRequest
            {
                DrawingId = drawingId,
                CharTypeId = charTypeId,
                IsRegenerate = false
            };

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _service.GenerateAsync(request));

            // Đảm bảo bảo toàn 100% credit phụ huynh và lượt tạo trong ngày của bé
            Assert.Equal(500, parent.RemainingMonthlyCredit);
            Assert.Equal(2, child.RemainingCharacterLimit);
            _mockAiCharGenRepo.Verify(r => r.Update(It.Is<AICharacterGenerate>(g => g.AIGenStatus == AIGenStatus.Failed)), Times.Once);
            _mockGenericCharRepo.Verify(r => r.AddAsync(It.IsAny<Character>()), Times.Never);
        }

        [Fact]
        public async Task TC_F01_05_AnalyzeAsync_ByDifferentUser_ThrowsUnauthorizedAccessException()
        {
            // Arrange: Tài khoản khác (không phải bé, cũng không phải phụ huynh của bé) gọi API
            var childId = Guid.NewGuid();
            var parentId = Guid.NewGuid();
            var strangerUserId = Guid.NewGuid();

            _mockCurrentUser.Setup(u => u.UserId).Returns(strangerUserId.ToString());
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId))
                .ReturnsAsync(new ChildProfile { Id = childId, ParentProfileId = parentId, RemainingCharacterLimit = 2 });

            var request = new AnalyzeDrawingRequest
            {
                ChildProfileId = childId,
                DrawingType = DrawingType.Uploaded,
                File = CreateFakeImageFile()
            };

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.AnalyzeAsync(request));
            _mockCloudinary.Verify(c => c.UploadImageAsync(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task TC_F01_06_AnalyzeAsync_ByParentWithoutChildProfileId_ThrowsArgumentException()
        {
            // Arrange: Phụ huynh đăng nhập nhưng quên chọn ChildProfileId (Guid.Empty) -> trả 400 nhắc chọn bé
            _mockCurrentUser.Setup(u => u.IsInRole("parent")).Returns(true);
            _mockCurrentUser.Setup(u => u.UserId).Returns(Guid.NewGuid().ToString());

            var request = new AnalyzeDrawingRequest
            {
                ChildProfileId = Guid.Empty,
                DrawingType = DrawingType.Uploaded,
                File = CreateFakeImageFile()
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.AnalyzeAsync(request));
            Assert.Contains("ChildProfileId", ex.Message);
        }

        [Fact]
        public async Task TC_F02_04_GenerateMultipleAsync_MoreThanFiveCharacters_ThrowsArgumentException()
        {
            // Arrange: Gửi 6 nhân vật vượt ngưỡng tối đa 5 nhân vật/lần
            var request = new GenerateMultipleCharactersRequest
            {
                DrawingId = Guid.NewGuid(),
                Characters = Enumerable.Range(1, 6).Select(i => new GenerateCharacterItemRequest
                {
                    CharacterIndex = i,
                    CharTypeId = Guid.NewGuid()
                }).ToList()
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.GenerateMultipleAsync(request));
            Assert.Contains("tối đa 5", ex.Message);
            _mockAiService.Verify(ai => ai.GenerateImageAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }
    }
}
