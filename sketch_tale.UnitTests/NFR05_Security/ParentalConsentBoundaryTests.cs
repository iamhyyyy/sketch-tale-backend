using AutoMapper;
using Moq;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Application.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;

namespace sketch_tale.UnitTests.NFR05_Security
{
    public class ParentalConsentBoundaryTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<IStoryRoleTemplateRepository> _mockRoleRepo;
        private readonly Mock<IUserStoryCharacterMappingRepository> _mockMappingRepo;
        private readonly Mock<ICharacterRepository> _mockCharacterRepo;
        private readonly Mock<IChildProfileRepository> _mockChildRepo;
        private readonly Mock<ICurrentUserService> _mockCurrentUser;

        private readonly UserStoryCharacterMappingService _mappingService;
        private readonly CharacterApprovalService _approvalService;

        public ParentalConsentBoundaryTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockMapper = new Mock<IMapper>();
            _mockRoleRepo = new Mock<IStoryRoleTemplateRepository>();
            _mockMappingRepo = new Mock<IUserStoryCharacterMappingRepository>();
            _mockCharacterRepo = new Mock<ICharacterRepository>();
            _mockChildRepo = new Mock<IChildProfileRepository>();
            _mockCurrentUser = new Mock<ICurrentUserService>();

            _mockUnitOfWork.Setup(u => u.StoryRoleTemplateRepository).Returns(_mockRoleRepo.Object);
            _mockUnitOfWork.Setup(u => u.UserStoryCharacterMappingRepository).Returns(_mockMappingRepo.Object);
            _mockUnitOfWork.Setup(u => u.CharacterRepository).Returns(_mockCharacterRepo.Object);
            _mockUnitOfWork.Setup(u => u.ChildProfileRepository).Returns(_mockChildRepo.Object);

            _mappingService = new UserStoryCharacterMappingService(_mockUnitOfWork.Object, _mockMapper.Object);
            _approvalService = new CharacterApprovalService(_mockUnitOfWork.Object, _mockMapper.Object, _mockCurrentUser.Object);
        }

        [Fact]
        public async Task TC_NFR05_01_AddMapping_SensitiveRole_RequiresParentApprovalSetsPending()
        {
            // Arrange: Vai nhạy cảm (RequiresParentApproval = true) -> trạng thái duyệt mapping phải là Pending
            var generatedStoryId = Guid.NewGuid();
            var roleId = Guid.NewGuid();
            var characterId = Guid.NewGuid();

            var dto = new CreateUserStoryCharacterMappingDto
            {
                GeneratedStoryId = generatedStoryId,
                StoryRoleTemplateId = roleId,
                CharacterId = characterId
            };
            var mappedEntity = new UserStoryCharacterMapping
            {
                Id = Guid.NewGuid(),
                GeneratedStoryId = generatedStoryId,
                StoryRoleTemplateId = roleId,
                CharacterId = characterId
            };

            _mockMapper.Setup(m => m.Map<UserStoryCharacterMapping>(dto)).Returns(mappedEntity);
            _mockMapper.Setup(m => m.Map<UserStoryCharacterMappingDto>(It.IsAny<UserStoryCharacterMapping>()))
                .Returns((UserStoryCharacterMapping src) => new UserStoryCharacterMappingDto
                {
                    Id = src.Id,
                    GeneratedStoryId = src.GeneratedStoryId,
                    StoryRoleTemplateId = src.StoryRoleTemplateId,
                    CharacterId = src.CharacterId,
                    ParentApprovalStatus = src.ParentApprovalStatus
                });

            _mockRoleRepo.Setup(r => r.GetByIdAsync(roleId))
                .ReturnsAsync(new StoryRoleTemplate { Id = roleId, RequiresParentApproval = true });
            _mockCharacterRepo.Setup(r => r.GetByIdAsync(characterId))
                .ReturnsAsync(new Character { Id = characterId, Status = CharacterStatus.Approved });

            // Act
            var result = await _mappingService.AddAsync(dto);

            // Assert
            Assert.Equal(ParentApprovalStatus.Pending, result.ParentApprovalStatus);
            _mockMappingRepo.Verify(r => r.AddAsync(It.Is<UserStoryCharacterMapping>(
                m => m.ParentApprovalStatus == ParentApprovalStatus.Pending)), Times.Once);
        }

        [Fact]
        public async Task TC_NFR05_02_AddMapping_UnapprovedCharacter_ShouldThrowInvalidOperationException()
        {
            var generatedStoryId = Guid.NewGuid();
            var roleId = Guid.NewGuid();
            var unapprovedCharacterId = Guid.NewGuid();

            var dto = new CreateUserStoryCharacterMappingDto
            {
                GeneratedStoryId = generatedStoryId,
                StoryRoleTemplateId = roleId,
                CharacterId = unapprovedCharacterId
            };
            var mappedEntity = new UserStoryCharacterMapping
            {
                Id = Guid.NewGuid(),
                GeneratedStoryId = generatedStoryId,
                StoryRoleTemplateId = roleId,
                CharacterId = unapprovedCharacterId
            };

            _mockMapper.Setup(m => m.Map<UserStoryCharacterMapping>(dto)).Returns(mappedEntity);
            _mockRoleRepo.Setup(r => r.GetByIdAsync(roleId))
                .ReturnsAsync(new StoryRoleTemplate { Id = roleId, RequiresParentApproval = false });
            _mockCharacterRepo.Setup(r => r.GetByIdAsync(unapprovedCharacterId))
                .ReturnsAsync(new Character { Id = unapprovedCharacterId, Status = CharacterStatus.Pending });

            // Act & Assert: Kỳ vọng hệ thống chặn và ném InvalidOperationException
            await Assert.ThrowsAsync<InvalidOperationException>(() => _mappingService.AddAsync(dto));
            _mockMappingRepo.Verify(r => r.AddAsync(It.IsAny<UserStoryCharacterMapping>()), Times.Never);
        }

        [Fact]
        public async Task TC_NFR05_03_GetAllCharactersByChildId_OtherChildTryingToAccess_ThrowsUnauthorizedAccessException()
        {
            // Arrange: Bé B đăng nhập nhưng cố xem danh sách nhân vật của Bé A
            var childAId = Guid.NewGuid();
            var childBId = Guid.NewGuid();

            _mockCurrentUser.Setup(u => u.UserId).Returns(childBId.ToString());
            _mockChildRepo.Setup(r => r.GetByIdAsync(childAId))
                .ReturnsAsync(new ChildProfile { Id = childAId, ParentProfileId = Guid.NewGuid() });
            _mockChildRepo.Setup(r => r.GetByUserIdAsync(childBId))
                .ReturnsAsync(new ChildProfile { Id = childBId, ParentProfileId = Guid.NewGuid() });

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                _approvalService.GetAllCharactersByChildIdAsync(childAId));
        }
    }
}
