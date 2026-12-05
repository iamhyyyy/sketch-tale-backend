using AutoMapper;
using Moq;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Application.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using sketch_tale.Domain.Interfaces;

namespace sketch_tale.UnitTests.WF04_ContentReport
{
    public class ContentReportAndChildProfileTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<IAuthService> _mockAuthService;

        private readonly Mock<IContentReportRepository> _mockReportRepo;
        private readonly Mock<IChildProfileRepository> _mockChildRepo;
        private readonly Mock<IEducationThemeRepository> _mockThemeRepo;

        private readonly ContentReportService _reportService;
        private readonly ChildProfileService _childProfileService;

        public ContentReportAndChildProfileTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockMapper = new Mock<IMapper>();
            _mockAuthService = new Mock<IAuthService>();

            _mockReportRepo = new Mock<IContentReportRepository>();
            _mockChildRepo = new Mock<IChildProfileRepository>();
            _mockThemeRepo = new Mock<IEducationThemeRepository>();

            _mockUnitOfWork.Setup(u => u.ContentReportRepository).Returns(_mockReportRepo.Object);
            _mockUnitOfWork.Setup(u => u.ChildProfileRepository).Returns(_mockChildRepo.Object);
            _mockUnitOfWork.Setup(u => u.EducationThemeRepository).Returns(_mockThemeRepo.Object);

            _reportService = new ContentReportService(_mockUnitOfWork.Object, _mockMapper.Object, _mockAuthService.Object);
            _childProfileService = new ChildProfileService(_mockUnitOfWork.Object, _mockMapper.Object);
        }


        [Fact]
        public async Task TC_F05_01_AddAsync_ByParent_SetsStatusPendingAndSavesReport()
        {
            // Arrange
            var targetStoryId = Guid.NewGuid();
            var dto = new CreateContentReportDto
            {
                TargetType = ReportTargetType.Story,
                TargetId = targetStoryId,
                Reason = "Nội dung chưa phù hợp với trẻ 6 tuổi",
                Status = ContentReportStatus.Resolve // Dù client truyền gì, Parent tạo phải bị ép về Pending
            };
            var entity = new ContentReport
            {
                Id = Guid.NewGuid(),
                TargetType = dto.TargetType,
                TargetId = targetStoryId,
                Reason = dto.Reason,
                Status = dto.Status
            };

            _mockMapper.Setup(m => m.Map<ContentReport>(dto)).Returns(entity);
            _mockAuthService.Setup(a => a.GetCurrentUserRoleAsync()).ReturnsAsync("parent");
            _mockMapper.Setup(m => m.Map<ContentReportDto>(entity))
                .Returns(() => new ContentReportDto
                {
                    Id = entity.Id,
                    TargetType = entity.TargetType,
                    TargetId = entity.TargetId,
                    Reason = entity.Reason,
                    Status = entity.Status
                });

            // Act
            var result = await _reportService.AddAsync(dto);

            // Assert
            Assert.Equal(ContentReportStatus.Pending, entity.Status);
            Assert.Equal(ContentReportStatus.Pending, result.Status);
            _mockReportRepo.Verify(r => r.AddAsync(entity), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_F05_02_Update_ByAdmin_TransitionsPendingToResolved()
        {
            // Arrange (State Transition: Pending -> Resolve bởi Admin)
            var reportId = Guid.NewGuid();
            var report = new ContentReport
            {
                Id = reportId,
                Status = ContentReportStatus.Pending,
                Reason = "Nội dung vi phạm"
            };
            var updateDto = new UpdateContentReportDto
            {
                TargetType = ReportTargetType.Story,
                TargetId = Guid.NewGuid(),
                Reason = "Đã xử lý ẩn truyện",
                Status = ContentReportStatus.Resolve
            };

            _mockReportRepo.Setup(r => r.GetByIdAsync(reportId)).ReturnsAsync(report);
            _mockAuthService.Setup(a => a.GetCurrentUserRoleAsync()).ReturnsAsync("admin");
            _mockMapper.Setup(m => m.Map(updateDto, report))
                .Callback<UpdateContentReportDto, ContentReport>((src, dest) => dest.Status = src.Status);

            // Act
            var updated = await _reportService.Update(reportId, updateDto);

            // Assert
            Assert.True(updated);
            Assert.Equal(ContentReportStatus.Resolve, report.Status);
            _mockReportRepo.Verify(r => r.Update(report), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_F05_03_Update_ByParentWhenAlreadyProcessing_ThrowsUnauthorizedAccessException()
        {
            // Arrange (Phân quyền & Chuyển trạng thái không hợp lệ: Parent không được sửa report đang Processing)
            var reportId = Guid.NewGuid();
            var report = new ContentReport { Id = reportId, Status = ContentReportStatus.Processing };

            _mockReportRepo.Setup(r => r.GetByIdAsync(reportId)).ReturnsAsync(report);
            _mockAuthService.Setup(a => a.GetCurrentUserRoleAsync()).ReturnsAsync("parent");

            var updateDto = new UpdateContentReportDto { Reason = "Sửa lại", Status = ContentReportStatus.Pending };

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _reportService.Update(reportId, updateDto));
        }

        [Fact]
        public async Task TC_ST_REPORT_01_Delete_ByAdmin_TransitionsStatusToDismissed()
        {
            // Arrange (State Transition: Pending -> Dismissed)
            var reportId = Guid.NewGuid();
            var report = new ContentReport { Id = reportId, Status = ContentReportStatus.Pending };

            _mockReportRepo.Setup(r => r.GetByIdAsync(reportId)).ReturnsAsync(report);
            _mockAuthService.Setup(a => a.GetCurrentUserRoleAsync()).ReturnsAsync("admin");

            // Act
            var result = await _reportService.Delete(reportId);

            // Assert
            Assert.True(result);
            Assert.Equal(ContentReportStatus.Dismissed, report.Status);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        // =========================================================================
        // F-06: Manage Child Profile (ChildProfileService)
        // =========================================================================

        [Fact]
        public async Task TC_F06_01_UpdateAllowedThemesAsync_ValidThemes_UpdatesChildAllowedThemes()
        {
            // Arrange
            var childId = Guid.NewGuid();
            var theme1Id = Guid.NewGuid();
            var theme2Id = Guid.NewGuid();

            var child = new ChildProfile { Id = childId, AllowedThemes = new List<EducationTheme>() };
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(child);
            _mockThemeRepo.Setup(r => r.GetByIdAsync(theme1Id)).ReturnsAsync(new EducationTheme { Id = theme1Id });
            _mockThemeRepo.Setup(r => r.GetByIdAsync(theme2Id)).ReturnsAsync(new EducationTheme { Id = theme2Id });

            // Act
            var updated = await _childProfileService.UpdateAllowedThemesAsync(childId, new List<Guid> { theme1Id, theme2Id });

            // Assert
            Assert.True(updated);
            Assert.Equal(2, child.AllowedThemes.Count);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_F06_02_UpdateChildProfileAsync_NegativeDailyTimeLimit_ThrowsArgumentException()
        {
            // Arrange: Giới hạn thời gian đọc mỗi ngày là số âm (-10)
            var childId = Guid.NewGuid();
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(new ChildProfile { Id = childId });

            var dto = new UpdateChildProfileDto { DailyTimeLimit = -10 };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() => _childProfileService.UpdateChildProfileAsync(childId, dto));
            Assert.Contains("không được âm", ex.Message);
        }

        [Fact]
        public async Task TC_F06_03_UpdateAllowedThemesAsync_ThemeNotFound_ThrowsKeyNotFoundException()
        {
            // Arrange: Truyền ThemeId không tồn tại
            var childId = Guid.NewGuid();
            var missingThemeId = Guid.NewGuid();

            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(new ChildProfile { Id = childId });
            _mockThemeRepo.Setup(r => r.GetByIdAsync(missingThemeId)).ReturnsAsync((EducationTheme?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                _childProfileService.UpdateAllowedThemesAsync(childId, new List<Guid> { missingThemeId }));
        }
    }
}
