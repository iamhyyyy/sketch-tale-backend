using AutoMapper;
using Moq;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Application.Services;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;

namespace sketch_tale.UnitTests.WF02_Character
{
    public class CharacterApprovalServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ICurrentUserService> _mockCurrentUser;
        private readonly Mock<ICharacterRepository> _mockCharacterRepo;
        private readonly Mock<IChildProfileRepository> _mockChildRepo;

        private readonly CharacterApprovalService _service;

        public CharacterApprovalServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockMapper = new Mock<IMapper>();
            _mockCurrentUser = new Mock<ICurrentUserService>();
            _mockCharacterRepo = new Mock<ICharacterRepository>();
            _mockChildRepo = new Mock<IChildProfileRepository>();

            _mockUnitOfWork.Setup(u => u.CharacterRepository).Returns(_mockCharacterRepo.Object);
            _mockUnitOfWork.Setup(u => u.ChildProfileRepository).Returns(_mockChildRepo.Object);

            _service = new CharacterApprovalService(
                _mockUnitOfWork.Object,
                _mockMapper.Object,
                _mockCurrentUser.Object
            );
        }


        [Fact]
        public async Task TC_F04_01_ApproveCharacterAsync_PendingByOwnerParent_TransitionsToApproved()
        {
            // Arrange (State Transition: Pending -> Approved)
            var characterId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var parentId = Guid.NewGuid();

            var character = new Character
            {
                Id = characterId,
                ChildProfileId = childId,
                Status = CharacterStatus.Pending
            };
            var child = new ChildProfile
            {
                Id = childId,
                ParentProfileId = parentId
            };

            _mockCharacterRepo.Setup(r => r.GetByIdAsync(characterId)).ReturnsAsync(character);
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(child);

            // Act
            var result = await _service.ApproveCharacterAsync(characterId, parentId);

            // Assert
            Assert.True(result);
            Assert.Equal(CharacterStatus.Approved, character.Status);
            _mockCharacterRepo.Verify(r => r.Update(character), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_F04_02_ApproveCharacterAsync_WhenNotPending_ThrowsInvalidOperationException()
        {
            // Arrange (Chuyển trạng thái KHÔNG HỢP LỆ bị từ chối: Preview -> Approved)
            var characterId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var parentId = Guid.NewGuid();

            var character = new Character
            {
                Id = characterId,
                ChildProfileId = childId,
                Status = CharacterStatus.Preview
            };
            var child = new ChildProfile { Id = childId, ParentProfileId = parentId };

            _mockCharacterRepo.Setup(r => r.GetByIdAsync(characterId)).ReturnsAsync(character);
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(child);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.ApproveCharacterAsync(characterId, parentId));
            Assert.Contains("Pending", ex.Message);
            Assert.Equal(CharacterStatus.Preview, character.Status);
        }

        [Fact]
        public async Task TC_F04_03_ApproveCharacterAsync_ByDifferentParent_ThrowsUnauthorizedAccessException()
        {
            // Arrange (Phân quyền: Phụ huynh khác không được duyệt nhân vật của con nhà người khác)
            var characterId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var ownerParentId = Guid.NewGuid();
            var strangerParentId = Guid.NewGuid();

            var character = new Character { Id = characterId, ChildProfileId = childId, Status = CharacterStatus.Pending };
            var child = new ChildProfile { Id = childId, ParentProfileId = ownerParentId };

            _mockCharacterRepo.Setup(r => r.GetByIdAsync(characterId)).ReturnsAsync(character);
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(child);

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                _service.ApproveCharacterAsync(characterId, strangerParentId));
            Assert.Equal(CharacterStatus.Pending, character.Status);
        }


        [Fact]
        public async Task TC_ST_CHAR_01_AcceptCharacterPreviewAsync_PreviewByOwnerChild_TransitionsToPending()
        {
            // Arrange (State Transition: Preview -> Pending)
            var characterId = Guid.NewGuid();
            var childId = Guid.NewGuid();

            var character = new Character { Id = characterId, ChildProfileId = childId, Status = CharacterStatus.Preview };
            _mockCharacterRepo.Setup(r => r.GetByIdAsync(characterId)).ReturnsAsync(character);

            // Act
            var result = await _service.AcceptCharacterPreviewAsync(characterId, childId);

            // Assert
            Assert.True(result);
            Assert.Equal(CharacterStatus.Pending, character.Status);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_ST_CHAR_02_RejectCharacterAsync_PendingByOwnerParent_TransitionsToRejected()
        {
            // Arrange (State Transition: Pending -> Rejected)
            var characterId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var parentId = Guid.NewGuid();

            var character = new Character { Id = characterId, ChildProfileId = childId, Status = CharacterStatus.Pending };
            var child = new ChildProfile { Id = childId, ParentProfileId = parentId };

            _mockCharacterRepo.Setup(r => r.GetByIdAsync(characterId)).ReturnsAsync(character);
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(child);

            // Act
            var result = await _service.RejectCharacterAsync(characterId, parentId);

            // Assert
            Assert.True(result);
            Assert.Equal(CharacterStatus.Rejected, character.Status);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task TC_ST_CHAR_03_CancelCharacterPreviewAsync_Preview_TransitionsToHiddenAndRefundsLimit()
        {
            // Arrange (State Transition: Preview -> Hidden + hoàn lại 1 lượt vẽ trong ngày)
            var characterId = Guid.NewGuid();
            var childId = Guid.NewGuid();

            var character = new Character { Id = characterId, ChildProfileId = childId, Status = CharacterStatus.Preview };
            var child = new ChildProfile { Id = childId, DailyCharacterLimit = 2, RemainingCharacterLimit = 1 };

            _mockCharacterRepo.Setup(r => r.GetByIdAsync(characterId)).ReturnsAsync(character);
            _mockCharacterRepo.Setup(r => r.HasOtherNonHiddenCharactersInSameDrawingAsync(characterId)).ReturnsAsync(false);
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(child);

            // Act
            var result = await _service.CancelCharacterPreviewAsync(characterId, childId);

            // Assert
            Assert.True(result);
            Assert.Equal(CharacterStatus.Hidden, character.Status);
            Assert.Equal(2, child.RemainingCharacterLimit); // 1 + 1 = 2 (<= DailyCharacterLimit)
            _mockChildRepo.Verify(r => r.Update(child), Times.Once);
        }

        [Fact]
        public async Task TC_ST_CHAR_05_CancelCharacterPreviewAsync_WhenOtherCharactersExistInSameDrawing_DoesNotRefundLimit()
        {
            // Arrange (Tranh nhiều nhân vật: còn con khác chưa hủy cùng DrawingId -> không hoàn lượt ngày)
            var characterId = Guid.NewGuid();
            var childId = Guid.NewGuid();

            var character = new Character { Id = characterId, ChildProfileId = childId, Status = CharacterStatus.Preview };
            var child = new ChildProfile { Id = childId, DailyCharacterLimit = 1, RemainingCharacterLimit = 0 };

            _mockCharacterRepo.Setup(r => r.GetByIdAsync(characterId)).ReturnsAsync(character);
            _mockCharacterRepo.Setup(r => r.HasOtherNonHiddenCharactersInSameDrawingAsync(characterId)).ReturnsAsync(true);
            _mockChildRepo.Setup(r => r.GetByIdAsync(childId)).ReturnsAsync(child);

            // Act
            var result = await _service.CancelCharacterPreviewAsync(characterId, childId);

            // Assert
            Assert.True(result);
            Assert.Equal(CharacterStatus.Hidden, character.Status);
            Assert.Equal(0, child.RemainingCharacterLimit);
            _mockChildRepo.Verify(r => r.Update(It.IsAny<ChildProfile>()), Times.Never);
        }

        [Fact]
        public async Task TC_ST_CHAR_04_AcceptCharacterPreviewAsync_AlreadyApproved_ThrowsInvalidOperationException()
        {
            // Arrange (Chuyển trạng thái KHÔNG HỢP LỆ bị từ chối: Approved -> Pending)
            var characterId = Guid.NewGuid();
            var childId = Guid.NewGuid();

            var character = new Character { Id = characterId, ChildProfileId = childId, Status = CharacterStatus.Approved };
            _mockCharacterRepo.Setup(r => r.GetByIdAsync(characterId)).ReturnsAsync(character);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.AcceptCharacterPreviewAsync(characterId, childId));
            Assert.Equal(CharacterStatus.Approved, character.Status);
        }

        [Fact]
        public async Task TC_ST_CHAR_06_AcceptAndCancelPreview_ByStrangerEvenWithVictimChildId_ThrowsUnauthorizedAccessException()
        {
            // Arrange (AUTH-5: người lạ truyền ?childProfileId=childId của bé khác vẫn bị chặn theo JWT UserId)
            var characterId = Guid.NewGuid();
            var victimChildId = Guid.NewGuid();
            var ownerParentId = Guid.NewGuid();
            var strangerUserId = Guid.NewGuid();

            var character = new Character { Id = characterId, ChildProfileId = victimChildId, Status = CharacterStatus.Preview };
            var victimChild = new ChildProfile { Id = victimChildId, ParentProfileId = ownerParentId };

            _mockCurrentUser.Setup(u => u.UserId).Returns(strangerUserId.ToString());
            _mockCharacterRepo.Setup(r => r.GetByIdAsync(characterId)).ReturnsAsync(character);
            _mockChildRepo.Setup(r => r.GetByIdAsync(victimChildId)).ReturnsAsync(victimChild);

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                _service.AcceptCharacterPreviewAsync(characterId, victimChildId));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                _service.CancelCharacterPreviewAsync(characterId, victimChildId));
            Assert.Equal(CharacterStatus.Preview, character.Status);
        }
    }
}
