using AutoMapper;
using Moq;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Application.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;

namespace sketch_tale.UnitTests.WF03_ReadingAndLearning
{
    public class AssignCharacterAndQuizTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ICurrentUserService> _mockCurrentUser;

        private readonly Mock<IStoryRoleTemplateRepository> _mockRoleRepo;
        private readonly Mock<IUserStoryCharacterMappingRepository> _mockMappingRepo;
        private readonly Mock<IReadingLogRepository> _mockReadingLogRepo;
        private readonly Mock<IChildProfileRepository> _mockChildRepo;
        private readonly Mock<IStoryQuizTemplateRepository> _mockQuizTemplateRepo;
        private readonly Mock<IChildQuizAnswerRepository> _mockQuizAnswerRepo;
        private readonly Mock<IGenericRepository<GeneratedStory>> _mockGenericGenStoryRepo;

        private readonly UserStoryCharacterMappingService _mappingService;
        private readonly ChildQuizAnswerService _quizAnswerService;

        public AssignCharacterAndQuizTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockMapper = new Mock<IMapper>();
            _mockCurrentUser = new Mock<ICurrentUserService>();

            _mockRoleRepo = new Mock<IStoryRoleTemplateRepository>();
            _mockMappingRepo = new Mock<IUserStoryCharacterMappingRepository>();
            _mockReadingLogRepo = new Mock<IReadingLogRepository>();
            _mockChildRepo = new Mock<IChildProfileRepository>();
            _mockQuizTemplateRepo = new Mock<IStoryQuizTemplateRepository>();
            _mockQuizAnswerRepo = new Mock<IChildQuizAnswerRepository>();
            _mockGenericGenStoryRepo = new Mock<IGenericRepository<GeneratedStory>>();

            _mockUnitOfWork.Setup(u => u.StoryRoleTemplateRepository).Returns(_mockRoleRepo.Object);
            _mockUnitOfWork.Setup(u => u.UserStoryCharacterMappingRepository).Returns(_mockMappingRepo.Object);
            _mockUnitOfWork.Setup(u => u.ReadingLogRepository).Returns(_mockReadingLogRepo.Object);
            _mockUnitOfWork.Setup(u => u.ChildProfileRepository).Returns(_mockChildRepo.Object);
            _mockUnitOfWork.Setup(u => u.StoryQuizTemplateRepository).Returns(_mockQuizTemplateRepo.Object);
            _mockUnitOfWork.Setup(u => u.ChildQuizAnswerRepository).Returns(_mockQuizAnswerRepo.Object);
            _mockUnitOfWork.Setup(u => u.Repository<GeneratedStory>()).Returns(_mockGenericGenStoryRepo.Object);

            _mappingService = new UserStoryCharacterMappingService(_mockUnitOfWork.Object, _mockMapper.Object);
            _quizAnswerService = new ChildQuizAnswerService(_mockUnitOfWork.Object, _mockMapper.Object, _mockCurrentUser.Object);
        }


        [Fact]
        public async Task TC_F11_01_AddAsync_NormalRole_SetsParentApprovalNotRequiredAndSaves()
        {
            // Arrange: Vai bình thường (RequiresParentApproval = false) -> NotRequired
            var genStoryId = Guid.NewGuid();
            var roleId = Guid.NewGuid();
            var charId = Guid.NewGuid();

            var dto = new CreateUserStoryCharacterMappingDto
            {
                GeneratedStoryId = genStoryId,
                StoryRoleTemplateId = roleId,
                CharacterId = charId
            };
            var entity = new UserStoryCharacterMapping
            {
                Id = Guid.NewGuid(),
                GeneratedStoryId = genStoryId,
                StoryRoleTemplateId = roleId,
                CharacterId = charId
            };

            _mockMapper.Setup(m => m.Map<UserStoryCharacterMapping>(dto)).Returns(entity);
            _mockMapper.Setup(m => m.Map<UserStoryCharacterMappingDto>(entity))
                .Returns(() => new UserStoryCharacterMappingDto
                {
                    Id = entity.Id,
                    GeneratedStoryId = genStoryId,
                    StoryRoleTemplateId = roleId,
                    CharacterId = charId,
                    ParentApprovalStatus = entity.ParentApprovalStatus
                });
            _mockRoleRepo.Setup(r => r.GetByIdAsync(roleId))
                .ReturnsAsync(new StoryRoleTemplate { Id = roleId, RequiresParentApproval = false });

            // Act
            var result = await _mappingService.AddAsync(dto);

            // Assert
            Assert.Equal(ParentApprovalStatus.NotRequired, result.ParentApprovalStatus);
            _mockMappingRepo.Verify(r => r.AddAsync(entity), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_F11_02_AddAsync_RoleTemplateNotFound_ThrowsException()
        {
            // Arrange: RoleId không tồn tại trong DB
            var missingRoleId = Guid.NewGuid();
            var dto = new CreateUserStoryCharacterMappingDto
            {
                GeneratedStoryId = Guid.NewGuid(),
                StoryRoleTemplateId = missingRoleId,
                CharacterId = Guid.NewGuid()
            };
            _mockMapper.Setup(m => m.Map<UserStoryCharacterMapping>(dto))
                .Returns(new UserStoryCharacterMapping { StoryRoleTemplateId = missingRoleId });
            _mockRoleRepo.Setup(r => r.GetByIdAsync(missingRoleId))
                .ReturnsAsync((StoryRoleTemplate?)null);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() => _mappingService.AddAsync(dto));
            Assert.Contains("không tồn tại", ex.Message);
        }

        [Fact]
        public async Task TC_F11_03_Delete_ExistingMapping_TransitionsParentApprovalStatusToRejected()
        {
            // Arrange (State Transition: UserStoryCharacterMapping -> Rejected)
            var mappingId = Guid.NewGuid();
            var mapping = new UserStoryCharacterMapping
            {
                Id = mappingId,
                ParentApprovalStatus = ParentApprovalStatus.Pending
            };
            _mockMappingRepo.Setup(r => r.GetByIdAsync(mappingId)).ReturnsAsync(mapping);

            // Act
            var deleted = await _mappingService.Delete(mappingId);

            // Assert
            Assert.True(deleted);
            Assert.Equal(ParentApprovalStatus.Rejected, mapping.ParentApprovalStatus);
            _mockMappingRepo.Verify(r => r.Update(mapping), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        // =========================================================================
        // F-12: Do Quiz (ChildQuizAnswerService)
        // =========================================================================

        [Fact]
        public async Task TC_F12_01_SubmitAnswerAsync_AllCorrectAndQuizCompleted_Awards3StarsAndScore10()
        {
            // Arrange: Truyện có 1 câu hỏi, bé trả lời đúng đáp án -> 10 điểm, hoàn thành 100%, nhận 3 sao
            var readingLogId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var genStoryId = Guid.NewGuid();
            var storyTemplateId = Guid.NewGuid();
            var quizId = Guid.NewGuid();

            var readingLog = new ReadingLog { Id = readingLogId, ChildProfileId = childId, GeneratedStoryId = genStoryId };
            var quiz = new StoryQuizTemplate { Id = quizId, StoryPageTemplateId = storyTemplateId, CorrectOptionIndex = 1, Status = CommonStatus.Active };

            _mockReadingLogRepo.Setup(r => r.GetByIdAsync(readingLogId)).ReturnsAsync(readingLog);
            _mockCurrentUser.Setup(u => u.UserId).Returns(childId.ToString());
            _mockChildRepo.Setup(r => r.GetByUserIdAsync(childId)).ReturnsAsync(new ChildProfile { Id = childId });
            _mockQuizTemplateRepo.Setup(r => r.GetByIdAsync(quizId)).ReturnsAsync(quiz);
            _mockQuizAnswerRepo.Setup(r => r.GetAnswerAsync(readingLogId, quizId)).ReturnsAsync((ChildQuizAnswer?)null);
            _mockGenericGenStoryRepo.Setup(r => r.GetByIdAsync(genStoryId))
                .ReturnsAsync(new GeneratedStory { Id = genStoryId, StoryTemplateId = storyTemplateId });
            _mockQuizTemplateRepo.Setup(r => r.GetQuizzesByStoryIdAsync(storyTemplateId))
                .ReturnsAsync(new List<StoryQuizTemplate> { quiz });
            _mockQuizAnswerRepo.Setup(r => r.GetAnswersByReadingLogIdAsync(readingLogId))
                .ReturnsAsync(new List<ChildQuizAnswer> { new ChildQuizAnswer { IsCorrect = true, QuizScore = 10 } });

            _mockMapper.Setup(m => m.Map<SubmitQuizAnswerResponseDto>(It.IsAny<ChildQuizAnswer>()))
                .Returns((ChildQuizAnswer a) => new SubmitQuizAnswerResponseDto
                {
                    Id = a.Id,
                    ChildProfileId = a.ChildProfileId,
                    ReadingLogId = a.ReadingLogId,
                    StoryQuizTemplateId = a.StoryQuizTemplateId,
                    SelectedOptionIndex = a.SelectedOptionIndex,
                    IsCorrect = a.IsCorrect,
                    QuizScore = a.QuizScore
                });

            var dto = new CreateChildQuizAnswerDto
            {
                ReadingLogId = readingLogId,
                StoryQuizTemplateId = quizId,
                SelectedOptionIndex = 1,
                ResponseTimeSeconds = 8
            };

            // Act
            var response = await _quizAnswerService.SubmitAnswerAsync(dto);

            // Assert
            Assert.True(response.IsCorrect);
            Assert.Equal(10, response.QuizScore);
            Assert.True(response.IsQuizCompleted);
            Assert.Equal(100.0, response.CompletionPercentage);
            Assert.Equal(3, response.Stars);
            _mockQuizAnswerRepo.Verify(r => r.AddAsync(It.IsAny<ChildQuizAnswer>()), Times.Once);
        }

        [Fact]
        public async Task TC_F12_02_SubmitAnswerAsync_NegativeSelectedOptionIndex_ThrowsArgumentException()
        {
            // Arrange: SelectedOptionIndex = -1 không hợp lệ
            var readingLogId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var quizId = Guid.NewGuid();

            _mockReadingLogRepo.Setup(r => r.GetByIdAsync(readingLogId))
                .ReturnsAsync(new ReadingLog { Id = readingLogId, ChildProfileId = childId });
            _mockCurrentUser.Setup(u => u.UserId).Returns(childId.ToString());
            _mockChildRepo.Setup(r => r.GetByUserIdAsync(childId))
                .ReturnsAsync(new ChildProfile { Id = childId });
            _mockQuizTemplateRepo.Setup(r => r.GetByIdAsync(quizId))
                .ReturnsAsync(new StoryQuizTemplate { Id = quizId, Status = CommonStatus.Active });

            var dto = new CreateChildQuizAnswerDto
            {
                ReadingLogId = readingLogId,
                StoryQuizTemplateId = quizId,
                SelectedOptionIndex = -1
            };

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => _quizAnswerService.SubmitAnswerAsync(dto));
        }

        [Fact]
        public async Task TC_F12_03_SubmitAnswerAsync_OtherChildReadingLog_ThrowsUnauthorizedAccessException()
        {
            // Arrange: Bé B cố nộp bài quiz vào phiên đọc của Bé A
            var readingLogId = Guid.NewGuid();
            var childAId = Guid.NewGuid();
            var childBId = Guid.NewGuid();

            _mockReadingLogRepo.Setup(r => r.GetByIdAsync(readingLogId))
                .ReturnsAsync(new ReadingLog { Id = readingLogId, ChildProfileId = childAId });
            _mockCurrentUser.Setup(u => u.UserId).Returns(childBId.ToString());
            _mockChildRepo.Setup(r => r.GetByUserIdAsync(childBId))
                .ReturnsAsync(new ChildProfile { Id = childBId });

            var dto = new CreateChildQuizAnswerDto
            {
                ReadingLogId = readingLogId,
                StoryQuizTemplateId = Guid.NewGuid(),
                SelectedOptionIndex = 0
            };

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _quizAnswerService.SubmitAnswerAsync(dto));
        }
    }
}
