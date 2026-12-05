using AutoMapper;
using Microsoft.AspNetCore.Http;
using Moq;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Application.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using sketch_tale.Domain.Interfaces;

namespace sketch_tale.UnitTests.WF05_Moderation
{
    public class InappropriateContentTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<IAuthService> _mockAuthService;

        private readonly Mock<IProhibitedThemeRepository> _mockThemeRepo;
        private readonly Mock<IRestrictedKeywordRepository> _mockKeywordRepo;

        private readonly ProhibitedThemeService _themeService;
        private readonly RestrictedKeywordService _keywordService;

        public InappropriateContentTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockMapper = new Mock<IMapper>();
            _mockAuthService = new Mock<IAuthService>();

            _mockThemeRepo = new Mock<IProhibitedThemeRepository>();
            _mockKeywordRepo = new Mock<IRestrictedKeywordRepository>();

            _mockUnitOfWork.Setup(u => u.ProhibitedThemeRepository).Returns(_mockThemeRepo.Object);
            _mockUnitOfWork.Setup(u => u.RestrictedKeywordRepository).Returns(_mockKeywordRepo.Object);

            _themeService = new ProhibitedThemeService(_mockUnitOfWork.Object, _mockMapper.Object, _mockAuthService.Object);
            _keywordService = new RestrictedKeywordService(_mockUnitOfWork.Object, _mockMapper.Object, _mockAuthService.Object);
        }


        [Fact]
        public async Task TC_F07_01_ProhibitedTheme_AddAsync_ByContentManagerWithPending_SavesSuccessfully()
        {
            // Arrange: Content Manager tạo ProhibitedTheme ở trạng thái Pending (hợp lệ)
            var dto = new CreateProhibitedThemeDto
            {
                Name = "Kinh dị",
                Description = "Chủ đề gây sợ hãi cho trẻ em",
                Status = CommonStatus.Pending
            };
            var entity = new ProhibitedTheme { Id = Guid.NewGuid(), Name = dto.Name, Status = CommonStatus.Pending };

            _mockMapper.Setup(m => m.Map<ProhibitedTheme>(dto)).Returns(entity);
            _mockAuthService.Setup(a => a.GetCurrentUserRoleAsync()).ReturnsAsync("contentmanager");
            _mockMapper.Setup(m => m.Map<ProhibitedThemeDto>(entity))
                .Returns(new ProhibitedThemeDto { Id = entity.Id, Name = entity.Name, Status = CommonStatus.Pending });

            // Act
            var result = await _themeService.AddAsync(dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(CommonStatus.Pending, result.Status);
            _mockThemeRepo.Verify(r => r.AddAsync(entity), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_F07_02_ProhibitedTheme_AddAsync_ByContentManagerWithActive_ThrowsBadHttpRequestException()
        {
            // Arrange (Quy tắc nghiệp vụ & phân quyền: ContentManager KHÔNG được tự tạo trạng thái Active)
            var dto = new CreateProhibitedThemeDto { Name = "Bạo lực", Status = CommonStatus.Active };
            var entity = new ProhibitedTheme { Id = Guid.NewGuid(), Name = dto.Name, Status = CommonStatus.Active };

            _mockMapper.Setup(m => m.Map<ProhibitedTheme>(dto)).Returns(entity);
            _mockAuthService.Setup(a => a.GetCurrentUserRoleAsync()).ReturnsAsync("contentmanager");

            // Act & Assert
            await Assert.ThrowsAsync<BadHttpRequestException>(() => _themeService.AddAsync(dto));
            _mockThemeRepo.Verify(r => r.AddAsync(It.IsAny<ProhibitedTheme>()), Times.Never);
        }

        [Fact]
        public async Task TC_F07_03_ProhibitedTheme_Update_ByContentManagerOnActiveItem_ThrowsUnauthorizedAccessException()
        {
            // Arrange (Phân quyền: ContentManager không được sửa mục đã Active do Admin duyệt)
            var themeId = Guid.NewGuid();
            var existing = new ProhibitedTheme { Id = themeId, Name = "Bạo lực", Status = CommonStatus.Active };

            _mockThemeRepo.Setup(r => r.GetByIdAsync(themeId)).ReturnsAsync(existing);
            _mockAuthService.Setup(a => a.GetCurrentUserRoleAsync()).ReturnsAsync("contentmanager");

            var dto = new UpdateProhibitedThemeDto { Name = "Bạo lực nhẹ", Status = CommonStatus.Pending };

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _themeService.Update(themeId, dto));
        }

        [Fact]
        public async Task TC_ST_MOD_01_RestrictedKeyword_Update_ByAdmin_TransitionsPendingToActive()
        {
            // Arrange (State Transition: Pending -> Active bởi Admin)
            var keywordId = Guid.NewGuid();
            var existing = new RestrictedKeyword { Id = keywordId, Keyword = "đánh nhau", Status = CommonStatus.Pending };
            var dto = new UpdateRestrictedKeywordDto { Keyword = "đánh nhau", Status = CommonStatus.Active };

            _mockKeywordRepo.Setup(r => r.GetByIdAsync(keywordId)).ReturnsAsync(existing);
            _mockAuthService.Setup(a => a.GetCurrentUserRoleAsync()).ReturnsAsync("admin");
            _mockMapper.Setup(m => m.Map(dto, existing))
                .Callback<UpdateRestrictedKeywordDto, RestrictedKeyword>((src, dest) => dest.Status = src.Status);

            // Act
            var updated = await _keywordService.Update(keywordId, dto);

            // Assert
            Assert.True(updated);
            Assert.Equal(CommonStatus.Active, existing.Status);
            _mockKeywordRepo.Verify(r => r.Update(existing), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_ST_MOD_02_RestrictedKeyword_Delete_ByAdmin_TransitionsToInactive()
        {
            // Arrange (State Transition: Active -> Inactive)
            var keywordId = Guid.NewGuid();
            var existing = new RestrictedKeyword { Id = keywordId, Keyword = "từ cấm cũ", Status = CommonStatus.Active };

            _mockKeywordRepo.Setup(r => r.GetByIdAsync(keywordId)).ReturnsAsync(existing);
            _mockAuthService.Setup(a => a.GetCurrentUserRoleAsync()).ReturnsAsync("admin");

            // Act
            var deleted = await _keywordService.Delete(keywordId);

            // Assert
            Assert.True(deleted);
            Assert.Equal(CommonStatus.Inactive, existing.Status);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }
    }
}
