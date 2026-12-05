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
    public class ReadingLogServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ICurrentUserService> _mockCurrentUser;

        private readonly Mock<IReadingLogRepository> _mockReadingLogRepo;
        private readonly Mock<IChildProfileRepository> _mockChildRepo;
        private readonly Mock<IGenericRepository<GeneratedStory>> _mockGenericGenStoryRepo;

        private readonly ReadingLogService _service;

        public ReadingLogServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockMapper = new Mock<IMapper>();
            _mockCurrentUser = new Mock<ICurrentUserService>();

            _mockReadingLogRepo = new Mock<IReadingLogRepository>();
            _mockChildRepo = new Mock<IChildProfileRepository>();
            _mockGenericGenStoryRepo = new Mock<IGenericRepository<GeneratedStory>>();

            _mockUnitOfWork.Setup(u => u.ReadingLogRepository).Returns(_mockReadingLogRepo.Object);
            _mockUnitOfWork.Setup(u => u.ChildProfileRepository).Returns(_mockChildRepo.Object);
            _mockUnitOfWork.Setup(u => u.Repository<GeneratedStory>()).Returns(_mockGenericGenStoryRepo.Object);

            _service = new ReadingLogService(
                _mockUnitOfWork.Object,
                _mockMapper.Object,
                _mockCurrentUser.Object
            );
        }


        [Fact]
        public async Task TC_F03_01_StartReadingSessionAsync_ValidOwnerChild_CreatesReadingLogAndSetsPage1()
        {
            // Arrange
            var childId = Guid.NewGuid();
            var genStoryId = Guid.NewGuid();
            var templateId = Guid.NewGuid();

            var genStory = new GeneratedStory
            {
                Id = genStoryId,
                ChildProfileId = childId,
                StoryTemplateId = templateId,
                LastPageRead = 0,
                Status = GeneratedStoryStatus.InProgress,
                StoryTemplate = new StoryTemplate
                {
                    Id = templateId,
                    Title = "Rùa và Thỏ",
                    TotalPageNumbers = 5,
                    CoverImageUrl = "https://demo/cover.png"
                }
            };

            _mockReadingLogRepo.Setup(r => r.GetGeneratedStoryWithTemplateAsync(genStoryId)).ReturnsAsync(genStory);
            _mockCurrentUser.Setup(u => u.UserId).Returns(childId.ToString());
            _mockChildRepo.Setup(r => r.GetByUserIdAsync(childId)).ReturnsAsync(new ChildProfile { Id = childId });
            _mockMapper.Setup(m => m.Map<ReadingLogDto>(It.IsAny<ReadingLog>()))
                .Returns((ReadingLog log) => new ReadingLogDto
                {
                    Id = log.Id,
                    ChildProfileId = log.ChildProfileId,
                    GeneratedStoryId = log.GeneratedStoryId,
                    IsCompleted = log.IsCompleted
                });

            // Act
            var result = await _service.StartReadingSessionAsync(new StartReadingLogDto { GeneratedStoryId = genStoryId });

            // Assert
            Assert.NotNull(result);
            Assert.Equal(1, genStory.LastPageRead);
            Assert.Equal(1, result.CurrentPage);
            Assert.Equal("Rùa và Thỏ", result.StoryTitle);
            Assert.False(result.IsCompleted);
            _mockReadingLogRepo.Verify(r => r.AddAsync(It.IsAny<ReadingLog>()), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_F03_02_UpdateReadingProgressAsync_PageExceedsTotalPages_ThrowsArgumentException()
        {
            // Arrange: Truyện chỉ có 5 trang nhưng gửi CurrentPage = 10
            var readingLogId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var genStoryId = Guid.NewGuid();

            var readingLog = new ReadingLog { Id = readingLogId, ChildProfileId = childId, GeneratedStoryId = genStoryId };
            var genStory = new GeneratedStory
            {
                Id = genStoryId,
                ChildProfileId = childId,
                StoryTemplate = new StoryTemplate { TotalPageNumbers = 5 }
            };

            _mockReadingLogRepo.Setup(r => r.GetByIdAsync(readingLogId)).ReturnsAsync(readingLog);
            _mockCurrentUser.Setup(u => u.UserId).Returns(childId.ToString());
            _mockChildRepo.Setup(r => r.GetByUserIdAsync(childId)).ReturnsAsync(new ChildProfile { Id = childId });
            _mockReadingLogRepo.Setup(r => r.GetGeneratedStoryWithTemplateAsync(genStoryId)).ReturnsAsync(genStory);

            var dto = new UpdateReadingProgressDto { CurrentPage = 10, ReadDurationSeconds = 30 };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateReadingProgressAsync(readingLogId, dto));
            Assert.Contains("vượt quá tổng số trang", ex.Message);
        }

        [Fact]
        public async Task TC_F03_03_StartReadingSessionAsync_OtherChildStory_ThrowsUnauthorizedAccessException()
        {
            // Arrange: Bé B cố bắt đầu phiên đọc cuốn truyện của Bé A
            var childAId = Guid.NewGuid();
            var childBId = Guid.NewGuid();
            var genStoryId = Guid.NewGuid();

            _mockReadingLogRepo.Setup(r => r.GetGeneratedStoryWithTemplateAsync(genStoryId))
                .ReturnsAsync(new GeneratedStory { Id = genStoryId, ChildProfileId = childAId });
            _mockCurrentUser.Setup(u => u.UserId).Returns(childBId.ToString());
            _mockChildRepo.Setup(r => r.GetByUserIdAsync(childBId))
                .ReturnsAsync(new ChildProfile { Id = childBId });

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                _service.StartReadingSessionAsync(new StartReadingLogDto { GeneratedStoryId = genStoryId }));
        }

        [Fact]
        public async Task TC_ST_GENSTORY_01_CompleteReadingSessionAsync_ValidLog_TransitionsGeneratedStoryToCompleted()
        {
            // Arrange (State Transition: GeneratedStory InProgress -> Completed)
            var readingLogId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var genStoryId = Guid.NewGuid();

            var readingLog = new ReadingLog
            {
                Id = readingLogId,
                ChildProfileId = childId,
                GeneratedStoryId = genStoryId,
                IsCompleted = false
            };
            var genStory = new GeneratedStory
            {
                Id = genStoryId,
                ChildProfileId = childId,
                Status = GeneratedStoryStatus.InProgress,
                LastPageRead = 4,
                StoryTemplate = new StoryTemplate { TotalPageNumbers = 5, Title = "Rùa và Thỏ" }
            };

            _mockReadingLogRepo.Setup(r => r.GetByIdAsync(readingLogId)).ReturnsAsync(readingLog);
            _mockCurrentUser.Setup(u => u.UserId).Returns(childId.ToString());
            _mockChildRepo.Setup(r => r.GetByUserIdAsync(childId)).ReturnsAsync(new ChildProfile { Id = childId });
            _mockReadingLogRepo.Setup(r => r.GetGeneratedStoryWithTemplateAsync(genStoryId)).ReturnsAsync(genStory);
            _mockReadingLogRepo.Setup(r => r.GetDailyUsageLogAsync(childId, It.IsAny<DateOnly>()))
                .ReturnsAsync((ChildDailyUsageLog?)null);
            _mockMapper.Setup(m => m.Map<ReadingLogDto>(readingLog))
                .Returns(() => new ReadingLogDto { Id = readingLogId, IsCompleted = readingLog.IsCompleted });

            // Act
            var result = await _service.CompleteReadingSessionAsync(readingLogId);

            // Assert
            Assert.True(readingLog.IsCompleted);
            Assert.True(result.IsCompleted);
            Assert.Equal(GeneratedStoryStatus.Completed, genStory.Status);
            Assert.Equal(5, genStory.LastPageRead);
            _mockReadingLogRepo.Verify(r => r.AddDailyUsageLogAsync(It.Is<ChildDailyUsageLog>(d => d.StoryReadCount == 1)), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }
    }
}
