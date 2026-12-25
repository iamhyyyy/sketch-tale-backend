using AutoMapper;
using Moq;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Helpers;
using sketch_tale.Application.Interfaces;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Application.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using sketch_tale.Domain.Interfaces;

namespace sketch_tale.UnitTests.WF01_StoryTemplate
{
    public class StoryPageChoiceTemplateTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ICloudinaryService> _mockCloudinary;
        private readonly Mock<ICurrentUserService> _mockCurrentUser;

        private readonly Mock<IStoryTemplateRepository> _mockStoryRepo;
        private readonly Mock<IStoryPageTemplateRepository> _mockPageRepo;
        private readonly Mock<IStoryPageChoiceTemplateRepository> _mockChoiceRepo;
        private readonly Mock<IRestrictedKeywordRepository> _mockKeywordRepo;
        private readonly Mock<IAzureTtsService> _mockTtsService;

        private readonly StoryPageChoiceTemplateService _choiceService;

        public StoryPageChoiceTemplateTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockMapper = new Mock<IMapper>();
            _mockCloudinary = new Mock<ICloudinaryService>();
            _mockCurrentUser = new Mock<ICurrentUserService>();

            _mockStoryRepo = new Mock<IStoryTemplateRepository>();
            _mockPageRepo = new Mock<IStoryPageTemplateRepository>();
            _mockChoiceRepo = new Mock<IStoryPageChoiceTemplateRepository>();
            _mockKeywordRepo = new Mock<IRestrictedKeywordRepository>();
            _mockTtsService = new Mock<IAzureTtsService>();

            _mockUnitOfWork.Setup(u => u.StoryTemplateRepository).Returns(_mockStoryRepo.Object);
            _mockUnitOfWork.Setup(u => u.StoryPageTemplateRepository).Returns(_mockPageRepo.Object);
            _mockUnitOfWork.Setup(u => u.StoryPageChoiceTemplateRepository).Returns(_mockChoiceRepo.Object);
            _mockUnitOfWork.Setup(u => u.RestrictedKeywordRepository).Returns(_mockKeywordRepo.Object);

            _choiceService = new StoryPageChoiceTemplateService(
                _mockUnitOfWork.Object,
                _mockMapper.Object,
                _mockCloudinary.Object,
                _mockCurrentUser.Object,
                _mockTtsService.Object
            );
        }

        [Fact]
        public async Task CreateChoiceAsync_ValidDto_AutoAssignsDisplayOrderAndSaves()
        {
            var storyId = Guid.NewGuid();
            var sourceId = Guid.NewGuid();
            var targetId = Guid.NewGuid();

            var sourcePage = new StoryPageTemplate { Id = sourceId, StoryTemplateId = storyId, IsEndingPage = false, Status = CommonStatus.Draft };
            var targetPage = new StoryPageTemplate { Id = targetId, StoryTemplateId = storyId, PageNumber = 2, Status = CommonStatus.Draft };

            _mockPageRepo.Setup(r => r.GetByIdAsync(sourceId)).ReturnsAsync(sourcePage);
            _mockPageRepo.Setup(r => r.GetByIdAsync(targetId)).ReturnsAsync(targetPage);
            _mockChoiceRepo.Setup(r => r.GetBySourcePageIdAsync(sourceId))
                .ReturnsAsync(new List<StoryPageChoiceTemplate>
                {
                    new StoryPageChoiceTemplate { Id = Guid.NewGuid(), SourcePageId = sourceId, TargetPageId = Guid.NewGuid(), DisplayOrder = 1 }
                });

            var dto = new CreateStoryPageChoiceTemplateDto
            {
                TargetPageId = targetId,
                ChoiceText = "  Đi vào khu rừng  "
            };
            var entity = new StoryPageChoiceTemplate { TargetPageId = targetId, ChoiceText = dto.ChoiceText };

            _mockMapper.Setup(m => m.Map<StoryPageChoiceTemplate>(dto)).Returns(entity);
            _mockMapper.Setup(m => m.Map<StoryPageChoiceTemplateDto>(entity)).Returns(new StoryPageChoiceTemplateDto
            {
                Id = entity.Id,
                SourcePageId = sourceId,
                TargetPageId = targetId,
                TargetPagePageNumber = 2,
                ChoiceText = "Đi vào khu rừng",
                DisplayOrder = 2
            });

            var result = await _choiceService.CreateChoiceAsync(sourceId, dto);

            Assert.Equal(sourceId, entity.SourcePageId);
            Assert.Equal("Đi vào khu rừng", entity.ChoiceText);
            Assert.Equal(2, entity.DisplayOrder);
            Assert.Equal(2, result.TargetPagePageNumber);
            _mockChoiceRepo.Verify(r => r.AddAsync(entity), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task CreateChoiceAsync_SourceIsEndingPage_ThrowsInvalidOperationException()
        {
            var storyId = Guid.NewGuid();
            var sourceId = Guid.NewGuid();
            var targetId = Guid.NewGuid();

            _mockPageRepo.Setup(r => r.GetByIdAsync(sourceId))
                .ReturnsAsync(new StoryPageTemplate { Id = sourceId, StoryTemplateId = storyId, IsEndingPage = true, Status = CommonStatus.Draft });

            var dto = new CreateStoryPageChoiceTemplateDto
            {
                TargetPageId = targetId,
                ChoiceText = "Đi tiếp"
            };

            await Assert.ThrowsAsync<InvalidOperationException>(() => _choiceService.CreateChoiceAsync(sourceId, dto));
        }

        [Fact]
        public async Task CreateChoiceAsync_TargetInDifferentStory_ThrowsInvalidOperationException()
        {
            var sourceId = Guid.NewGuid();
            var targetId = Guid.NewGuid();

            _mockPageRepo.Setup(r => r.GetByIdAsync(sourceId))
                .ReturnsAsync(new StoryPageTemplate { Id = sourceId, StoryTemplateId = Guid.NewGuid(), Status = CommonStatus.Draft });
            _mockPageRepo.Setup(r => r.GetByIdAsync(targetId))
                .ReturnsAsync(new StoryPageTemplate { Id = targetId, StoryTemplateId = Guid.NewGuid(), Status = CommonStatus.Draft });

            var dto = new CreateStoryPageChoiceTemplateDto
            {
                TargetPageId = targetId,
                ChoiceText = "Đi tiếp"
            };

            await Assert.ThrowsAsync<InvalidOperationException>(() => _choiceService.CreateChoiceAsync(sourceId, dto));
        }

        [Fact]
        public async Task CreateChoiceAsync_ExceedsMax3Choices_ThrowsInvalidOperationException()
        {
            var storyId = Guid.NewGuid();
            var sourceId = Guid.NewGuid();
            var targetId = Guid.NewGuid();

            _mockPageRepo.Setup(r => r.GetByIdAsync(sourceId))
                .ReturnsAsync(new StoryPageTemplate { Id = sourceId, StoryTemplateId = storyId, Status = CommonStatus.Draft });
            _mockPageRepo.Setup(r => r.GetByIdAsync(targetId))
                .ReturnsAsync(new StoryPageTemplate { Id = targetId, StoryTemplateId = storyId, Status = CommonStatus.Draft });
            _mockChoiceRepo.Setup(r => r.GetBySourcePageIdAsync(sourceId))
                .ReturnsAsync(new List<StoryPageChoiceTemplate>
                {
                    new() { Id = Guid.NewGuid(), TargetPageId = Guid.NewGuid(), DisplayOrder = 1 },
                    new() { Id = Guid.NewGuid(), TargetPageId = Guid.NewGuid(), DisplayOrder = 2 },
                    new() { Id = Guid.NewGuid(), TargetPageId = Guid.NewGuid(), DisplayOrder = 3 }
                });

            var dto = new CreateStoryPageChoiceTemplateDto
            {
                TargetPageId = targetId,
                ChoiceText = "Lựa chọn thứ 4"
            };

            await Assert.ThrowsAsync<InvalidOperationException>(() => _choiceService.CreateChoiceAsync(sourceId, dto));
        }

        [Fact]
        public async Task DeleteChoiceAsync_ExistingChoiceInDraftStory_HardDeletesAndCompletes()
        {
            var storyId = Guid.NewGuid();
            var choiceId = Guid.NewGuid();
            var choice = new StoryPageChoiceTemplate
            {
                Id = choiceId,
                SourcePage = new StoryPageTemplate { Id = Guid.NewGuid(), StoryTemplateId = storyId, Status = CommonStatus.Draft }
            };
            _mockChoiceRepo.Setup(r => r.GetByIdWithPagesAsync(choiceId)).ReturnsAsync(choice);
            _mockStoryRepo.Setup(r => r.GetByIdAsync(storyId))
                .ReturnsAsync(new StoryTemplate { Id = storyId, Status = CommonStatus.Draft });

            var result = await _choiceService.DeleteChoiceAsync(choiceId);

            Assert.True(result);
            _mockChoiceRepo.Verify(r => r.Delete(choice), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task DeleteChoiceAsync_PublishedStory_ThrowsInvalidOperationException()
        {
            var storyId = Guid.NewGuid();
            var choiceId = Guid.NewGuid();
            var choice = new StoryPageChoiceTemplate
            {
                Id = choiceId,
                SourcePage = new StoryPageTemplate { Id = Guid.NewGuid(), StoryTemplateId = storyId, Status = CommonStatus.Active }
            };
            _mockChoiceRepo.Setup(r => r.GetByIdWithPagesAsync(choiceId)).ReturnsAsync(choice);
            _mockStoryRepo.Setup(r => r.GetByIdAsync(storyId))
                .ReturnsAsync(new StoryTemplate { Id = storyId, Status = CommonStatus.Active });

            await Assert.ThrowsAsync<InvalidOperationException>(() => _choiceService.DeleteChoiceAsync(choiceId));
            _mockChoiceRepo.Verify(r => r.Delete(It.IsAny<StoryPageChoiceTemplate>()), Times.Never);
        }

        [Fact]
        public async Task UpdateChoiceAsync_PublishedStory_ThrowsInvalidOperationException()
        {
            var storyId = Guid.NewGuid();
            var choiceId = Guid.NewGuid();
            var choice = new StoryPageChoiceTemplate
            {
                Id = choiceId,
                SourcePageId = Guid.NewGuid(),
                TargetPageId = Guid.NewGuid(),
                SourcePage = new StoryPageTemplate { Id = Guid.NewGuid(), StoryTemplateId = storyId, Status = CommonStatus.Active }
            };
            _mockChoiceRepo.Setup(r => r.GetByIdWithPagesAsync(choiceId)).ReturnsAsync(choice);
            _mockStoryRepo.Setup(r => r.GetByIdAsync(storyId))
                .ReturnsAsync(new StoryTemplate { Id = storyId, Status = CommonStatus.Active });

            var dto = new UpdateStoryPageChoiceTemplateDto { ChoiceText = "Đổi chữ" };

            await Assert.ThrowsAsync<InvalidOperationException>(() => _choiceService.UpdateChoiceAsync(choiceId, dto));
            _mockChoiceRepo.Verify(r => r.Update(It.IsAny<StoryPageChoiceTemplate>()), Times.Never);
        }

        [Fact]
        public void StoryGraphValidator_ValidBranchingGraph_ReturnsNoErrors()
        {
            var p1 = new StoryPageTemplate { Id = Guid.NewGuid(), PageNumber = 1, RawText = "Mở đầu", IsStartPage = true };
            var p2 = new StoryPageTemplate { Id = Guid.NewGuid(), PageNumber = 2, RawText = "Kết 1", IsEndingPage = true };
            var p3 = new StoryPageTemplate { Id = Guid.NewGuid(), PageNumber = 3, RawText = "Kết 2", IsEndingPage = true };

            var choices = new List<StoryPageChoiceTemplate>
            {
                new() { SourcePageId = p1.Id, TargetPageId = p2.Id, ChoiceText = "Đi bộ", RequiredCanFly = false },
                new() { SourcePageId = p1.Id, TargetPageId = p3.Id, ChoiceText = "Bay lên", RequiredCanFly = true }
            };

            var errors = StoryGraphValidator.Validate(new[] { p1, p2, p3 }, choices);
            Assert.Empty(errors);
        }

        [Fact]
        public void StoryGraphValidator_DeadEndAndOnlyFlyChoice_ReturnsErrors()
        {
            var p1 = new StoryPageTemplate { Id = Guid.NewGuid(), PageNumber = 1, RawText = "Mở đầu", IsStartPage = true };
            var p2 = new StoryPageTemplate { Id = Guid.NewGuid(), PageNumber = 2, RawText = "Trang cụt", IsEndingPage = false };
            var p3 = new StoryPageTemplate { Id = Guid.NewGuid(), PageNumber = 3, RawText = "Kết", IsEndingPage = true };

            var choices = new List<StoryPageChoiceTemplate>
            {
                new() { SourcePageId = p1.Id, TargetPageId = p2.Id, ChoiceText = "Chỉ bay mới qua", RequiredCanFly = true }
            };

            var errors = StoryGraphValidator.Validate(new[] { p1, p2, p3 }, choices);
            Assert.Contains(errors, e => e.Contains("không yêu cầu bay/bơi"));
            Assert.Contains(errors, e => e.Contains("chưa có lựa chọn đi tiếp"));
            Assert.Contains(errors, e => e.Contains("không thể đi tới từ trang bắt đầu"));
        }

        [Fact]
        public async Task CreateChoiceAsync_RestrictedKeywordInChoiceText_ThrowsBeforeTts()
        {
            var sourceId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            _mockKeywordRepo.Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<RestrictedKeyword>
                {
                    new() { Keyword = "đánh nhau", Status = CommonStatus.Active }
                });

            var dto = new CreateStoryPageChoiceTemplateDto
            {
                TargetPageId = targetId,
                ChoiceText = "Đi đánh nhau"
            };

            await Assert.ThrowsAsync<ArgumentException>(() => _choiceService.CreateChoiceAsync(sourceId, dto));
            _mockTtsService.Verify(t => t.GenerateAudioAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateChoiceAsync_NoAudioAndTtsSucceeds_SetsChoiceAudioUrl()
        {
            var storyId = Guid.NewGuid();
            var sourceId = Guid.NewGuid();
            var targetId = Guid.NewGuid();

            _mockPageRepo.Setup(r => r.GetByIdAsync(sourceId))
                .ReturnsAsync(new StoryPageTemplate { Id = sourceId, StoryTemplateId = storyId, Status = CommonStatus.Draft });
            _mockPageRepo.Setup(r => r.GetByIdAsync(targetId))
                .ReturnsAsync(new StoryPageTemplate { Id = targetId, StoryTemplateId = storyId, PageNumber = 2, Status = CommonStatus.Draft });
            _mockChoiceRepo.Setup(r => r.GetBySourcePageIdAsync(sourceId))
                .ReturnsAsync(new List<StoryPageChoiceTemplate>());
            _mockTtsService.Setup(t => t.GenerateAudioAsync("Đi vào khu rừng", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new byte[] { 10, 20, 30 });
            _mockCloudinary.Setup(c => c.UploadAudioAsync(It.IsAny<byte[]>(), It.IsAny<string>(), "SketchTale/choice-audios"))
                .ReturnsAsync("https://res.cloudinary.com/demo/choice_tts.mp3");

            var dto = new CreateStoryPageChoiceTemplateDto
            {
                TargetPageId = targetId,
                ChoiceText = "Đi vào khu rừng"
            };
            var entity = new StoryPageChoiceTemplate { TargetPageId = targetId, ChoiceText = dto.ChoiceText };
            _mockMapper.Setup(m => m.Map<StoryPageChoiceTemplate>(dto)).Returns(entity);
            _mockMapper.Setup(m => m.Map<StoryPageChoiceTemplateDto>(entity)).Returns(new StoryPageChoiceTemplateDto
            {
                ChoiceAudioUrl = "https://res.cloudinary.com/demo/choice_tts.mp3"
            });

            var result = await _choiceService.CreateChoiceAsync(sourceId, dto);

            Assert.Equal("https://res.cloudinary.com/demo/choice_tts.mp3", entity.ChoiceAudioUrl);
            Assert.Equal("https://res.cloudinary.com/demo/choice_tts.mp3", result.ChoiceAudioUrl);
        }
    }
}
