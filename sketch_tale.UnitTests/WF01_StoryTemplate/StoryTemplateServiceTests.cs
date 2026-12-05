using AutoMapper;
using Moq;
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
    public class StoryTemplateServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ICloudinaryService> _mockCloudinary;
        private readonly Mock<ICurrentUserService> _mockCurrentUser;
        private readonly Mock<IStoryTemplateRepository> _mockStoryRepo;
        private readonly Mock<IChildProfileRepository> _mockChildRepo;

        private readonly StoryTemplateService _service;

        public StoryTemplateServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockMapper = new Mock<IMapper>();
            _mockCloudinary = new Mock<ICloudinaryService>();
            _mockCurrentUser = new Mock<ICurrentUserService>();
            _mockStoryRepo = new Mock<IStoryTemplateRepository>();
            _mockChildRepo = new Mock<IChildProfileRepository>();

            _mockUnitOfWork.Setup(u => u.StoryTemplateRepository).Returns(_mockStoryRepo.Object);
            _mockUnitOfWork.Setup(u => u.ChildProfileRepository).Returns(_mockChildRepo.Object);

            _service = new StoryTemplateService(
                _mockUnitOfWork.Object,
                _mockMapper.Object,
                _mockCloudinary.Object,
                _mockCurrentUser.Object
            );
        }

        [Fact]
        public async Task TC_F08_01_CreateAsync_ValidDtoWithoutFile_SetsDraftStatusAndSaves()
        {
            // Arrange
            var themeId = Guid.NewGuid();
            var dto = new CreateStoryTemplateDto
            {
                EducationThemeId = themeId,
                Title = "Rùa và Thỏ",
                Description = "Truyện ngụ ngôn giáo dục tính kiên trì",
                CoverImageUrl = " https://res.cloudinary.com/demo/cover.png "
            };
            var entity = new StoryTemplate
            {
                Id = Guid.NewGuid(),
                EducationThemeId = themeId,
                Title = dto.Title,
                Description = dto.Description
            };

            _mockMapper.Setup(m => m.Map<StoryTemplate>(dto)).Returns(entity);
            _mockMapper.Setup(m => m.Map<StoryTemplateDto>(entity)).Returns(new StoryTemplateDto
            {
                Id = entity.Id,
                Title = entity.Title,
                CoverImageUrl = "https://res.cloudinary.com/demo/cover.png",
                Status = CommonStatus.Draft
            });

            // Act
            var result = await _service.CreateAsync(dto, file: null);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(CommonStatus.Draft, entity.Status);
            Assert.Equal("https://res.cloudinary.com/demo/cover.png", entity.CoverImageUrl);
            _mockStoryRepo.Verify(r => r.AddAsync(entity), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_F08_02_GetStories_AsChildWithAllowedThemes_ReturnsOnlyAllowedStories()
        {
            // Arrange: Bé đăng nhập và phụ huynh chỉ cho phép themeAnimals (chặn themeSciFi)
            var childId = Guid.NewGuid();
            var themeAnimals = Guid.NewGuid();
            var themeSciFi = Guid.NewGuid();

            var activeStories = new List<StoryTemplate>
            {
                new StoryTemplate { Id = Guid.NewGuid(), Title = "Rùa và Thỏ", EducationThemeId = themeAnimals, Status = CommonStatus.Active },
                new StoryTemplate { Id = Guid.NewGuid(), Title = "Cuộc chiến vũ trụ", EducationThemeId = themeSciFi, Status = CommonStatus.Active }
            };
            var childProfile = new ChildProfile
            {
                Id = childId,
                AllowedThemes = new List<EducationTheme> { new EducationTheme { Id = themeAnimals } },
                StoryTemplateRecommends = new List<StoryTemplate>()
            };

            _mockStoryRepo.Setup(r => r.getStories()).ReturnsAsync(activeStories);
            _mockCurrentUser.Setup(u => u.IsInRole("Child")).Returns(true);
            _mockCurrentUser.Setup(u => u.UserId).Returns(childId.ToString());
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(childProfile);

            _mockMapper.Setup(m => m.Map<IEnumerable<StoryTemplateDto>>(It.IsAny<IEnumerable<StoryTemplate>>()))
                .Returns((IEnumerable<StoryTemplate> src) => src.Select(s => new StoryTemplateDto
                {
                    Id = s.Id,
                    Title = s.Title,
                    EducationThemeId = s.EducationThemeId,
                    Status = s.Status
                }).ToList());

            // Act
            var result = (await _service.GetStories()).ToList();

            // Assert: Chỉ trả về đúng 1 truyện thuộc chủ đề Động vật
            Assert.Single(result);
            Assert.Equal("Rùa và Thỏ", result[0].Title);
        }

        [Fact]
        public async Task TC_F08_03_PublishStoryAsync_MissingCoverImage_ThrowsInvalidOperationException()
        {
            // Arrange (Chuyển trạng thái KHÔNG HỢP LỆ bị từ chối: Draft thiếu ảnh bìa -> Active)
            var storyId = Guid.NewGuid();
            var draftStory = new StoryTemplate
            {
                Id = storyId,
                Title = "Truyện thiếu ảnh bìa",
                CoverImageUrl = "",
                Status = CommonStatus.Draft
            };

            _mockStoryRepo.Setup(r => r.GetByIdAsync(storyId)).ReturnsAsync(draftStory);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.PublishStoryAsync(storyId));
            Assert.Contains("CoverImageUrl", ex.Message);
            Assert.Equal(CommonStatus.Draft, draftStory.Status);
        }
    }
}
