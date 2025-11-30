using FluentAssertions;
using Moq;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Users.Roles.Commands;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Comprehensive unit tests for Role Management command handlers.
/// Tests role and permission management including:
/// - Role assignment with validation
/// - Role revocation with authorization checks
/// - Permission granting with duplicate prevention
/// - Domain service integration for business rules
/// </summary>
public sealed class RoleManagementCommandHandlersTests
{
    #region AssignRoleCommandHandler Tests

    public class AssignRoleCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IUserRoleRepository> _userRoleRepositoryMock;
        private readonly Mock<IRoleAssignmentDomainService> _roleAssignmentDomainServiceMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly AssignRoleCommandHandler _handler;

        public AssignRoleCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _userRoleRepositoryMock = new Mock<IUserRoleRepository>();
            _roleAssignmentDomainServiceMock = new Mock<IRoleAssignmentDomainService>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new AssignRoleCommandHandler(
                _userRepositoryMock.Object,
                _userRoleRepositoryMock.Object,
                _roleAssignmentDomainServiceMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidRoleAssignment_ShouldReturnSuccess()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var assigningUserId = Guid.NewGuid();
            var command = new AssignRoleCommand(
                targetUserId,
                "Editor",
                "Can edit content",
                false,
                assigningUserId);

            var targetUser = CreateValidUser();
            var assigningUser = CreateValidUser();

            SetupSuccessfulRoleAssignment(targetUser, assigningUser, targetUserId, assigningUserId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithNonExistentTargetUser_ShouldReturnNotFoundError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var assigningUserId = Guid.NewGuid();
            var command = new AssignRoleCommand(
                targetUserId,
                "Editor",
                "Can edit content",
                false,
                assigningUserId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.NotFound(targetUserId));
        }

        [Fact]
        public async Task Handle_WithNonExistentAssigningUser_ShouldReturnNotFoundError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var assigningUserId = Guid.NewGuid();
            var command = new AssignRoleCommand(
                targetUserId,
                "Editor",
                "Can edit content",
                false,
                assigningUserId);

            var targetUser = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(assigningUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.NotFound(assigningUserId));
        }

        [Fact]
        public async Task Handle_WithInvalidRoleName_ShouldReturnValidationError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var assigningUserId = Guid.NewGuid();
            var command = new AssignRoleCommand(
                targetUserId,
                "", // Invalid empty role name
                "Can edit content",
                false,
                assigningUserId);

            var targetUser = CreateValidUser();
            var assigningUser = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(assigningUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(assigningUser);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WhenCannotAssignRole_ShouldReturnDomainServiceError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var assigningUserId = Guid.NewGuid();
            var command = new AssignRoleCommand(
                targetUserId,
                "Admin",
                "Administrator role",
                true,
                assigningUserId);

            var targetUser = CreateValidUser();
            var assigningUser = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(assigningUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(assigningUser);

            _userRoleRepositoryMock
                .Setup(x => x.GetUserRoleNamesAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<string>());

            _userRoleRepositoryMock
                .Setup(x => x.GetUserRoleNamesAsync(assigningUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<string> { "Editor" });

            var domainError = Error.Problem("Authorization", "Cannot assign admin role without admin permissions");
            _roleAssignmentDomainServiceMock
                .Setup(x => x.CanAssignRole(
                    It.IsAny<Role>(),
                    assigningUser,
                    targetUser,
                    It.IsAny<IReadOnlyCollection<string>>(),
                    It.IsAny<IReadOnlyCollection<string>>()))
                .Returns(Result.Failure(domainError));

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(domainError);
        }

        [Fact]
        public async Task Handle_WithValidAssignment_ShouldAddUserRoleToRepository()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var assigningUserId = Guid.NewGuid();
            var command = new AssignRoleCommand(
                targetUserId,
                "Editor",
                "Can edit content",
                false,
                assigningUserId);

            var targetUser = CreateValidUser();
            var assigningUser = CreateValidUser();

            SetupSuccessfulRoleAssignment(targetUser, assigningUser, targetUserId, assigningUserId);

            UserRole? capturedUserRole = null;
            _userRoleRepositoryMock
                .Setup(x => x.AddAsync(It.IsAny<UserRole>(), It.IsAny<CancellationToken>()))
                .Callback<UserRole, CancellationToken>((role, _) => capturedUserRole = role)
                .Returns(Task.CompletedTask);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _userRoleRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<UserRole>(), It.IsAny<CancellationToken>()),
                Times.Once);

            capturedUserRole.Should().NotBeNull();
            capturedUserRole!.UserId.Should().Be(targetUserId);
            capturedUserRole.Role.Name.Should().Be("Editor");
        }

        [Fact]
        public async Task Handle_WithValidAssignment_ShouldSaveChangesToDatabase()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var assigningUserId = Guid.NewGuid();
            var command = new AssignRoleCommand(
                targetUserId,
                "Editor",
                "Can edit content",
                false,
                assigningUserId);

            var targetUser = CreateValidUser();
            var assigningUser = CreateValidUser();

            SetupSuccessfulRoleAssignment(targetUser, assigningUser, targetUserId, assigningUserId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var assigningUserId = Guid.NewGuid();
            var command = new AssignRoleCommand(
                targetUserId,
                "Editor",
                "Can edit content",
                false,
                assigningUserId);
            var cancellationTokenSource = new CancellationTokenSource();
            var cancellationToken = cancellationTokenSource.Token;

            var targetUser = CreateValidUser();
            var assigningUser = CreateValidUser();

            SetupSuccessfulRoleAssignment(targetUser, assigningUser, targetUserId, assigningUserId);

            // Act
            var result = await _handler.Handle(command, cancellationToken);

            // Assert
            _userRepositoryMock.Verify(
                x => x.GetByIdAsync(targetUserId, cancellationToken),
                Times.Once);

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(cancellationToken),
                Times.Once);
        }

        private void SetupSuccessfulRoleAssignment(User targetUser, User assigningUser, Guid targetUserId, Guid assigningUserId)
        {
            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(assigningUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(assigningUser);

            _userRoleRepositoryMock
                .Setup(x => x.GetUserRoleNamesAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<string>());

            _userRoleRepositoryMock
                .Setup(x => x.GetUserRoleNamesAsync(assigningUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<string> { "Admin" });

            _roleAssignmentDomainServiceMock
                .Setup(x => x.CanAssignRole(
                    It.IsAny<Role>(),
                    assigningUser,
                    targetUser,
                    It.IsAny<IReadOnlyCollection<string>>(),
                    It.IsAny<IReadOnlyCollection<string>>()))
                .Returns(Result.Success());

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
        }
    }

    #endregion

    #region RevokeRoleCommandHandler Tests

    public class RevokeRoleCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IUserRoleRepository> _userRoleRepositoryMock;
        private readonly Mock<IRoleAssignmentDomainService> _roleAssignmentDomainServiceMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly RevokeRoleCommandHandler _handler;

        public RevokeRoleCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _userRoleRepositoryMock = new Mock<IUserRoleRepository>();
            _roleAssignmentDomainServiceMock = new Mock<IRoleAssignmentDomainService>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new RevokeRoleCommandHandler(
                _userRepositoryMock.Object,
                _userRoleRepositoryMock.Object,
                _roleAssignmentDomainServiceMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidRoleRevocation_ShouldReturnSuccess()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var revokingUserId = Guid.NewGuid();
            var command = new RevokeRoleCommand(targetUserId, "Editor", revokingUserId);

            var targetUser = CreateValidUser();
            var revokingUser = CreateValidUser();
            var userRole = CreateUserRole(targetUserId, "Editor");

            SetupSuccessfulRoleRevocation(targetUser, revokingUser, userRole, targetUserId, revokingUserId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithNonExistentTargetUser_ShouldReturnNotFoundError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var revokingUserId = Guid.NewGuid();
            var command = new RevokeRoleCommand(targetUserId, "Editor", revokingUserId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.NotFound(targetUserId));
        }

        [Fact]
        public async Task Handle_WithNonExistentRevokingUser_ShouldReturnNotFoundError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var revokingUserId = Guid.NewGuid();
            var command = new RevokeRoleCommand(targetUserId, "Editor", revokingUserId);

            var targetUser = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(revokingUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.NotFound(revokingUserId));
        }

        [Fact]
        public async Task Handle_WithNonExistentUserRole_ShouldReturnRoleNotAssignedError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var revokingUserId = Guid.NewGuid();
            var command = new RevokeRoleCommand(targetUserId, "Editor", revokingUserId);

            var targetUser = CreateValidUser();
            var revokingUser = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(revokingUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(revokingUser);

            _userRoleRepositoryMock
                .Setup(x => x.GetActiveUserRoleAsync(targetUserId, "Editor", It.IsAny<CancellationToken>()))
                .ReturnsAsync((UserRole?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("Users.RoleAssignment.RoleNotAssigned");
        }

        [Fact]
        public async Task Handle_WhenCannotRevokeRole_ShouldReturnDomainServiceError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var revokingUserId = Guid.NewGuid();
            var command = new RevokeRoleCommand(targetUserId, "Admin", revokingUserId);

            var targetUser = CreateValidUser();
            var revokingUser = CreateValidUser();
            var userRole = CreateUserRole(targetUserId, "Admin");

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(revokingUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(revokingUser);

            _userRoleRepositoryMock
                .Setup(x => x.GetActiveUserRoleAsync(targetUserId, "Admin", It.IsAny<CancellationToken>()))
                .ReturnsAsync(userRole);

            _userRoleRepositoryMock
                .Setup(x => x.GetUserRoleNamesAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<string> { "Admin" });

            _userRoleRepositoryMock
                .Setup(x => x.GetUserRoleNamesAsync(revokingUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<string> { "Editor" });

            var domainError = Error.Problem("Authorization", "Cannot revoke admin role without proper permissions");
            _roleAssignmentDomainServiceMock
                .Setup(x => x.CanRevokeRole(
                    It.IsAny<Role>(),
                    revokingUser,
                    targetUser,
                    It.IsAny<IReadOnlyCollection<string>>(),
                    It.IsAny<IReadOnlyCollection<string>>()))
                .Returns(Result.Failure(domainError));

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(domainError);
        }

        [Fact]
        public async Task Handle_WithValidRevocation_ShouldMarkRoleAsRevoked()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var revokingUserId = Guid.NewGuid();
            var command = new RevokeRoleCommand(targetUserId, "Editor", revokingUserId);

            var targetUser = CreateValidUser();
            var revokingUser = CreateValidUser();
            var userRole = CreateUserRole(targetUserId, "Editor");

            SetupSuccessfulRoleRevocation(targetUser, revokingUser, userRole, targetUserId, revokingUserId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            userRole.IsActive.Should().BeFalse();
            userRole.RevokedAt.Should().NotBeNull();
            userRole.RevokedBy.Should().Be(revokingUserId);
        }

        [Fact]
        public async Task Handle_WithValidRevocation_ShouldSaveChangesToDatabase()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var revokingUserId = Guid.NewGuid();
            var command = new RevokeRoleCommand(targetUserId, "Editor", revokingUserId);

            var targetUser = CreateValidUser();
            var revokingUser = CreateValidUser();
            var userRole = CreateUserRole(targetUserId, "Editor");

            SetupSuccessfulRoleRevocation(targetUser, revokingUser, userRole, targetUserId, revokingUserId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _userRoleRepositoryMock.Verify(
                x => x.UpdateAsync(userRole, It.IsAny<CancellationToken>()),
                Times.Once);

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }

        private void SetupSuccessfulRoleRevocation(
            User targetUser,
            User revokingUser,
            UserRole userRole,
            Guid targetUserId,
            Guid revokingUserId)
        {
            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(revokingUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(revokingUser);

            _userRoleRepositoryMock
                .Setup(x => x.GetActiveUserRoleAsync(targetUserId, userRole.Role.Name, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userRole);

            _userRoleRepositoryMock
                .Setup(x => x.GetUserRoleNamesAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<string> { userRole.Role.Name });

            _userRoleRepositoryMock
                .Setup(x => x.GetUserRoleNamesAsync(revokingUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<string> { "Admin" });

            _roleAssignmentDomainServiceMock
                .Setup(x => x.CanRevokeRole(
                    It.IsAny<Role>(),
                    revokingUser,
                    targetUser,
                    It.IsAny<IReadOnlyCollection<string>>(),
                    It.IsAny<IReadOnlyCollection<string>>()))
                .Returns(Result.Success());

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
        }
    }

    #endregion

    #region GrantPermissionCommandHandler Tests

    public class GrantPermissionCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IUserPermissionRepository> _userPermissionRepositoryMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly GrantPermissionCommandHandler _handler;

        public GrantPermissionCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _userPermissionRepositoryMock = new Mock<IUserPermissionRepository>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new GrantPermissionCommandHandler(
                _userRepositoryMock.Object,
                _userPermissionRepositoryMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidPermission_ShouldReturnSuccess()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var grantingUserId = Guid.NewGuid();
            var command = new GrantPermissionCommand(
                targetUserId,
                "edit",
                "content",
                "Can edit content",
                grantingUserId);

            var targetUser = CreateValidUser();
            var grantingUser = CreateValidUser();

            SetupSuccessfulPermissionGrant(targetUser, grantingUser, targetUserId, grantingUserId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithNonExistentTargetUser_ShouldReturnNotFoundError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var grantingUserId = Guid.NewGuid();
            var command = new GrantPermissionCommand(
                targetUserId,
                "edit",
                "content",
                "Can edit content",
                grantingUserId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.NotFound(targetUserId));
        }

        [Fact]
        public async Task Handle_WithNonExistentGrantingUser_ShouldReturnNotFoundError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var grantingUserId = Guid.NewGuid();
            var command = new GrantPermissionCommand(
                targetUserId,
                "edit",
                "content",
                "Can edit content",
                grantingUserId);

            var targetUser = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(grantingUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.NotFound(grantingUserId));
        }

        [Fact]
        public async Task Handle_WithInvalidPermissionName_ShouldReturnValidationError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var grantingUserId = Guid.NewGuid();
            var command = new GrantPermissionCommand(
                targetUserId,
                "", // Invalid empty permission name
                "content",
                "Can edit content",
                grantingUserId);

            var targetUser = CreateValidUser();
            var grantingUser = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(grantingUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(grantingUser);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithAlreadyGrantedPermission_ShouldReturnConflictError()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var grantingUserId = Guid.NewGuid();
            var command = new GrantPermissionCommand(
                targetUserId,
                "edit",
                "content",
                "Can edit content",
                grantingUserId);

            var targetUser = CreateValidUser();
            var grantingUser = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(grantingUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(grantingUser);

            _userPermissionRepositoryMock
                .Setup(x => x.HasActivePermissionAsync(
                    targetUserId,
                    "edit",
                    "content",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("Users.Permission.AlreadyGranted");
        }

        [Fact]
        public async Task Handle_WithValidPermission_ShouldAddUserPermissionToRepository()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var grantingUserId = Guid.NewGuid();
            var command = new GrantPermissionCommand(
                targetUserId,
                "edit",
                "content",
                "Can edit content",
                grantingUserId);

            var targetUser = CreateValidUser();
            var grantingUser = CreateValidUser();

            SetupSuccessfulPermissionGrant(targetUser, grantingUser, targetUserId, grantingUserId);

            UserPermission? capturedPermission = null;
            _userPermissionRepositoryMock
                .Setup(x => x.AddAsync(It.IsAny<UserPermission>(), It.IsAny<CancellationToken>()))
                .Callback<UserPermission, CancellationToken>((permission, _) => capturedPermission = permission)
                .Returns(Task.CompletedTask);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _userPermissionRepositoryMock.Verify(
                x => x.AddAsync(It.IsAny<UserPermission>(), It.IsAny<CancellationToken>()),
                Times.Once);

            capturedPermission.Should().NotBeNull();
            capturedPermission!.UserId.Should().Be(targetUserId);
            capturedPermission.Permission.Name.Should().Be("edit");
            capturedPermission.Permission.Category.Should().Be("content");
        }

        [Fact]
        public async Task Handle_WithValidPermission_ShouldSaveChangesToDatabase()
        {
            // Arrange
            var targetUserId = Guid.NewGuid();
            var grantingUserId = Guid.NewGuid();
            var command = new GrantPermissionCommand(
                targetUserId,
                "edit",
                "content",
                "Can edit content",
                grantingUserId);

            var targetUser = CreateValidUser();
            var grantingUser = CreateValidUser();

            SetupSuccessfulPermissionGrant(targetUser, grantingUser, targetUserId, grantingUserId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }

        private void SetupSuccessfulPermissionGrant(
            User targetUser,
            User grantingUser,
            Guid targetUserId,
            Guid grantingUserId)
        {
            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(targetUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(targetUser);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(grantingUserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(grantingUser);

            _userPermissionRepositoryMock
                .Setup(x => x.HasActivePermissionAsync(
                    targetUserId,
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
        }
    }

    #endregion

    #region Helper Methods

    private static User CreateValidUser(bool confirmEmail = true)
    {
        var userResult = User.Create(
            "Test",
            "User",
            "testuser",
            "testuser@example.com",
            "hashedPassword123");

        var user = userResult.Value;

        if (confirmEmail)
        {
            user.ConfirmEmail();
        }

        return user;
    }

    private static UserRole CreateUserRole(Guid userId, string roleName)
    {
        var roleResult = Role.Create(roleName, $"{roleName} role description", false);
        var userRoleResult = UserRole.Assign(userId, roleResult.Value, Guid.NewGuid());
        return userRoleResult.Value;
    }

    #endregion
}
