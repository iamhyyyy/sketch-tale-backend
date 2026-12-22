using AutoMapper;
using Moq;
using System.Text.Json;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Application.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using sketch_tale.Domain.Interfaces;

namespace sketch_tale.UnitTests.WF01_StoryTemplate
{
    public class StoryQuizAndVocabularyTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ICloudinaryService> _mockCloudinary;
        private readonly Mock<ICurrentUserService> _mockCurrentUser;

        private readonly Mock<IStoryTemplateRepository> _mockStoryRepo;
        private readonly Mock<IStoryQuizTemplateRepository> _mockQuizRepo;
        private readonly Mock<IStoryPageTemplateRepository> _mockPageRepo;
        private readonly Mock<IVocabularyTemplateRepository> _mockVocabRepo;

        private readonly StoryQuizTemplateService _quizService;
        private readonly VocabularyTemplateService _vocabService;

        public StoryQuizAndVocabularyTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockMapper = new Mock<IMapper>();
            _mockCloudinary = new Mock<ICloudinaryService>();
            _mockCurrentUser = new Mock<ICurrentUserService>();

            _mockStoryRepo = new Mock<IStoryTemplateRepository>();
            _mockQuizRepo = new Mock<IStoryQuizTemplateRepository>();
            _mockPageRepo = new Mock<IStoryPageTemplateRepository>();
            _mockVocabRepo = new Mock<IVocabularyTemplateRepository>();

            _mockUnitOfWork.Setup(u => u.StoryTemplateRepository).Returns(_mockStoryRepo.Object);
            _mockUnitOfWork.Setup(u => u.StoryQuizTemplateRepository).Returns(_mockQuizRepo.Object);
            _mockUnitOfWork.Setup(u => u.StoryPageTemplateRepository).Returns(_mockPageRepo.Object);
            _mockUnitOfWork.Setup(u => u.VocabularyTemplateRepository).Returns(_mockVocabRepo.Object);

            _quizService = new StoryQuizTemplateService(
                _mockUnitOfWork.Object,
                _mockMapper.Object,
                _mockCloudinary.Object,
                _mockCurrentUser.Object
            );
            _vocabService = new VocabularyTemplateService(_mockUnitOfWork.Object, _mockMapper.Object);
        }

        
        [Fact]
        public async Task TC_F09_01_CreateQuizAsync_ValidDto_SerializesOptionsAndSavesActiveQuiz()
        {
            // Arrange
            var pageId = Guid.NewGuid();
            var dto = new CreateStoryQuizTemplateDto
            {
                QuestionText = "Ai là người thắng cuộc đua trong truyện Rùa và Thỏ?",
                Options = new List<string> { "Bạn Rùa", "Bạn Thỏ", "Bạn Sóc" },
                CorrectOptionIndex = 0
            };
            var entity = new StoryQuizTemplate
            {
                QuestionText = dto.QuestionText,
                CorrectOptionIndex = dto.CorrectOptionIndex
            };

            _mockPageRepo.Setup(r => r.GetByIdAsync(pageId))
                .ReturnsAsync(new StoryPageTemplate { Id = pageId, Status = CommonStatus.Draft });
            _mockMapper.Setup(m => m.Map<StoryQuizTemplate>(dto)).Returns(entity);
            _mockMapper.Setup(m => m.Map<StoryQuizTemplateDto>(entity)).Returns(new StoryQuizTemplateDto
            {
                Id = entity.Id,
                StoryPageTemplateId = pageId,
                QuestionText = dto.QuestionText,
                CorrectOptionIndex = 0,
                Status = CommonStatus.Active
            });

            // Act
            var result = await _quizService.CreateQuizAsync(pageId, dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(CommonStatus.Active, entity.Status);
            Assert.Equal(pageId, entity.StoryPageTemplateId);
            Assert.Equal(3, result.Options.Count);
            var deserializedOptions = JsonSerializer.Deserialize<List<string>>(entity.OptionsJson);
            Assert.NotNull(deserializedOptions);
            Assert.Contains("Bạn Rùa", deserializedOptions);
            _mockQuizRepo.Verify(r => r.AddAsync(entity), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_F09_02_CreateQuizAsync_InvalidCorrectOptionIndex_ThrowsArgumentException()
        {
            // Arrange: Chỉ có 2 đáp án (index 0, 1) nhưng truyền CorrectOptionIndex = 5
            var pageId = Guid.NewGuid();
            _mockPageRepo.Setup(r => r.GetByIdAsync(pageId))
                .ReturnsAsync(new StoryPageTemplate { Id = pageId, Status = CommonStatus.Draft });

            var dto = new CreateStoryQuizTemplateDto
            {
                QuestionText = "Câu hỏi test?",
                Options = new List<string> { "Đáp án A", "Đáp án B" },
                CorrectOptionIndex = 5
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() => _quizService.CreateQuizAsync(pageId, dto));
            Assert.Contains("CorrectOptionIndex", ex.Message);
            _mockQuizRepo.Verify(r => r.AddAsync(It.IsAny<StoryQuizTemplate>()), Times.Never);
        }

        [Fact]
        public async Task TC_F09_03_CreateQuizAsync_StoryPageTemplateNotFound_ThrowsKeyNotFoundException()
        {
            // Arrange: StoryPageTemplateId không tồn tại trong DB
            var invalidPageId = Guid.NewGuid();
            _mockPageRepo.Setup(r => r.GetByIdAsync(invalidPageId))
                .ReturnsAsync((StoryPageTemplate?)null);

            var dto = new CreateStoryQuizTemplateDto
            {
                QuestionText = "Câu hỏi test?",
                Options = new List<string> { "A", "B" },
                CorrectOptionIndex = 0
            };

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _quizService.CreateQuizAsync(invalidPageId, dto));
        }


        [Fact]
        public async Task TC_F10_01_CreateVocabAsync_WordExistsInPageRawText_CreatesVocabSuccessfully()
        {
            // Arrange: Từ vựng "kiên trì" có xuất hiện trong RawText của trang truyện
            var pageId = Guid.NewGuid();
            var page = new StoryPageTemplate
            {
                Id = pageId,
                Status = CommonStatus.Draft,
                RawText = "Bạn Rùa rất kiên trì bước từng bước về đích."
            };
            var dto = new CreateVocabularyTemplateDto
            {
                WordVi = "kiên trì",
                Meaning = "Bền bỉ, không bỏ cuộc giữa chừng"
            };
            var entity = new VocabularyTemplate { Id = Guid.NewGuid() };

            _mockPageRepo.Setup(r => r.GetByIdAsync(pageId)).ReturnsAsync(page);
            _mockVocabRepo.Setup(r => r.GetByPageAndWordAsync(pageId, "kiên trì"))
                .ReturnsAsync((VocabularyTemplate?)null);
            _mockMapper.Setup(m => m.Map<VocabularyTemplate>(dto)).Returns(entity);
            _mockMapper.Setup(m => m.Map<VocabularyTemplateDto>(entity)).Returns(new VocabularyTemplateDto
            {
                Id = entity.Id,
                StoryPageTemplateId = pageId,
                WordVi = "kiên trì",
                Meaning = dto.Meaning
            });

            // Act
            var result = await _vocabService.CreateVocabAsync(pageId, dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("kiên trì", entity.WordVi);
            Assert.Equal(pageId, entity.StoryPageTemplateId);
            _mockVocabRepo.Verify(r => r.AddAsync(entity), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_F10_02_CreateVocabAsync_WordNotInPageRawText_ThrowsArgumentException()
        {
            // Arrange: Từ vựng "tàu vũ trụ" KHÔNG có trong RawText của trang
            var pageId = Guid.NewGuid();
            var page = new StoryPageTemplate
            {
                Id = pageId,
                Status = CommonStatus.Draft,
                RawText = "Bạn Rùa rất kiên trì bước từng bước về đích."
            };
            _mockPageRepo.Setup(r => r.GetByIdAsync(pageId)).ReturnsAsync(page);

            var dto = new CreateVocabularyTemplateDto
            {
                WordVi = "tàu vũ trụ",
                Meaning = "Phương tiện bay ngoài không gian"
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() => _vocabService.CreateVocabAsync(pageId, dto));
            Assert.Contains("phải xuất hiện trong nội dung văn bản", ex.Message);
        }

        [Fact]
        public async Task TC_F10_03_CreateVocabAsync_DuplicateWordOnSamePage_ThrowsInvalidOperationException()
        {
            // Arrange: Từ vựng "kiên trì" đã tồn tại trên trang này rồi
            var pageId = Guid.NewGuid();
            var page = new StoryPageTemplate
            {
                Id = pageId,
                Status = CommonStatus.Draft,
                RawText = "Bạn Rùa rất kiên trì."
            };
            _mockPageRepo.Setup(r => r.GetByIdAsync(pageId)).ReturnsAsync(page);
            _mockVocabRepo.Setup(r => r.GetByPageAndWordAsync(pageId, "kiên trì"))
                .ReturnsAsync(new VocabularyTemplate { Id = Guid.NewGuid(), WordVi = "kiên trì" });

            var dto = new CreateVocabularyTemplateDto
            {
                WordVi = "kiên trì",
                Meaning = "Không bỏ cuộc"
            };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _vocabService.CreateVocabAsync(pageId, dto));
            Assert.Contains("đã tồn tại", ex.Message);
        }
    }
}
