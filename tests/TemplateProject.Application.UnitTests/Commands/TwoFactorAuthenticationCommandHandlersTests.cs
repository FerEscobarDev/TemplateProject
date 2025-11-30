using FluentAssertions;
using Moq;
using OtpNet;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.ManageTwoFactor;
using TemplateProject.Domain.Auth;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;
using System.Text.Json;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Comprehensive unit tests for Two-Factor Authentication command handlers.
/// Tests all 2FA operations including:
/// - QR code generation
/// - 2FA enablement with TOTP validation
/// - 2FA disablement
/// - Recovery code retrieval and regeneration
/// </summary>
public sealed class TwoFactorAuthenticationCommandHandlersTests
{
    #region GenerateTwoFactorQrCodeCommandHandler Tests

    public class GenerateTwoFactorQrCodeCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<ITwoFactorService> _twoFactorServiceMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly GenerateTwoFactorQrCodeCommandHandler _handler;

        public GenerateTwoFactorQrCodeCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _twoFactorServiceMock = new Mock<ITwoFactorService>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new GenerateTwoFactorQrCodeCommandHandler(
                _userRepositoryMock.Object,
                _twoFactorServiceMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidUser_ShouldGenerateSecretAndQrCode()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new GenerateTwoFactorQrCodeCommand(userId);
            var user = CreateValidUser();
            var expectedSecret = "JBSWY3DPEHPK3PXP";
            var expectedQrUri = "otpauth://totp/TemplateProject:user@example.com?secret=JBSWY3DPEHPK3PXP&issuer=TemplateProject";

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _twoFactorServiceMock
                .Setup(x => x.GenerateSecretKey())
                .Returns(expectedSecret);

            _twoFactorServiceMock
                .Setup(x => x.GenerateQrCodeUri(user.Email.Value, expectedSecret))
                .Returns(expectedQrUri);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().NotBeNull();
            result.Value.SecretKey.Should().Be(expectedSecret);
            result.Value.QrCodeUri.Should().Be(expectedQrUri);
        }

        [Fact]
        public async Task Handle_WithExistingSecretKey_ShouldReturnExistingSecret()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new GenerateTwoFactorQrCodeCommand(userId);
            var user = CreateValidUser();
            var existingSecret = "EXISTING_SECRET_KEY";
            var expectedQrUri = $"otpauth://totp/TemplateProject:{user.Email.Value}?secret={existingSecret}&issuer=TemplateProject";

            user.GenerateTwoFactorSecret(existingSecret);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _twoFactorServiceMock
                .Setup(x => x.GenerateQrCodeUri(user.Email.Value, existingSecret))
                .Returns(expectedQrUri);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.SecretKey.Should().Be(existingSecret);
            result.Value.QrCodeUri.Should().Be(expectedQrUri);

            // Should not generate new secret or save to database
            _twoFactorServiceMock.Verify(
                x => x.GenerateSecretKey(),
                Times.Never);

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task Handle_WithNonExistentUser_ShouldReturnInvalidTokenError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new GenerateTwoFactorQrCodeCommand(userId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(AuthErrors.InvalidToken());
        }

        [Fact]
        public async Task Handle_WithValidUser_ShouldStoreSecretInUser()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new GenerateTwoFactorQrCodeCommand(userId);
            var user = CreateValidUser();
            var expectedSecret = "NEW_SECRET_KEY";

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _twoFactorServiceMock
                .Setup(x => x.GenerateSecretKey())
                .Returns(expectedSecret);

            _twoFactorServiceMock
                .Setup(x => x.GenerateQrCodeUri(It.IsAny<string>(), It.IsAny<string>()))
                .Returns("qr-uri");

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            user.TwoFactorSecretKey.Should().Be(expectedSecret);

            _userRepositoryMock.Verify(
                x => x.UpdateAsync(user, It.IsAny<CancellationToken>()),
                Times.Once);

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }

    #endregion

    #region Enable2FaCommandHandler Tests

    public class Enable2FaCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<ITwoFactorService> _twoFactorServiceMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Enable2FaCommandHandler _handler;

        public Enable2FaCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _twoFactorServiceMock = new Mock<ITwoFactorService>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new Enable2FaCommandHandler(
                _userRepositoryMock.Object,
                _twoFactorServiceMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidCodeAndSecret_ShouldEnableTwoFactor()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var secretKey = "JBSWY3DPEHPK3PXP";
            var validCode = GenerateValidTotpCode(secretKey);
            var command = new Enable2FaCommand { Code = validCode };
            command.SetUserId(userId);
            var user = CreateValidUser();

            user.GenerateTwoFactorSecret(secretKey);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            var recoveryCodes = new string[] { "code1", "code2", "code3", "code4", "code5", "code6", "code7", "code8" };
            _twoFactorServiceMock
                .Setup(x => x.GenerateRecoveryCodes(8))
                .Returns(recoveryCodes);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            user.TwoFactorEnabled.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithNonExistentUser_ShouldReturnInvalidTokenError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new Enable2FaCommand { Code = "123456" };
            command.SetUserId(userId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(AuthErrors.InvalidToken());
        }

        [Fact]
        public async Task Handle_WithoutSecretKey_ShouldReturnTwoFactorNotEnabledError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new Enable2FaCommand { Code = "123456" };
            command.SetUserId(userId);
            var user = CreateValidUser();
            // User has no secret key generated

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(AuthErrors.TwoFactorNotEnabled());
        }

        [Fact]
        public async Task Handle_WithValidCode_ShouldGenerateRecoveryCodes()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var secretKey = "JBSWY3DPEHPK3PXP";
            var validCode = GenerateValidTotpCode(secretKey);
            var command = new Enable2FaCommand { Code = validCode };
            command.SetUserId(userId);
            var user = CreateValidUser();

            user.GenerateTwoFactorSecret(secretKey);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            var expectedRecoveryCodes = new string[] { "code1", "code2", "code3", "code4", "code5", "code6", "code7", "code8" };
            _twoFactorServiceMock
                .Setup(x => x.GenerateRecoveryCodes(8))
                .Returns(expectedRecoveryCodes);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _twoFactorServiceMock.Verify(
                x => x.GenerateRecoveryCodes(8),
                Times.Once);

            user.TwoFactorRecoveryCodes.Should().NotBeNullOrEmpty();
            var storedCodes = JsonSerializer.Deserialize<List<string>>(user.TwoFactorRecoveryCodes!);
            storedCodes.Should().BeEquivalentTo(expectedRecoveryCodes);
        }

        [Fact]
        public async Task Handle_WithValidCode_ShouldSaveChangesToDatabase()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var secretKey = "JBSWY3DPEHPK3PXP";
            var validCode = GenerateValidTotpCode(secretKey);
            var command = new Enable2FaCommand { Code = validCode };
            command.SetUserId(userId);
            var user = CreateValidUser();

            user.GenerateTwoFactorSecret(secretKey);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _twoFactorServiceMock
                .Setup(x => x.GenerateRecoveryCodes(8))
                .Returns(new string[] { "code1", "code2", "code3", "code4", "code5", "code6", "code7", "code8" });

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _userRepositoryMock.Verify(
                x => x.UpdateAsync(user, It.IsAny<CancellationToken>()),
                Times.Once);

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }

    #endregion

    #region Disable2FaCommandHandler Tests

    public class Disable2FaCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Disable2FaCommandHandler _handler;

        public Disable2FaCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new Disable2FaCommandHandler(
                _userRepositoryMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidCode_ShouldDisableTwoFactor()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var user = CreateValidUserWith2FA();
            var validCode = GenerateValidTotpCode(user.TwoFactorSecretKey!);
            var command = new Disable2FaCommand { Code = validCode };
            command.SetUserId(userId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            user.TwoFactorEnabled.Should().BeFalse();
            user.TwoFactorSecretKey.Should().BeNull();
            user.TwoFactorRecoveryCodes.Should().BeNull();
        }

        [Fact]
        public async Task Handle_WithNonExistentUser_ShouldReturnTwoFactorNotEnabledError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new Disable2FaCommand { Code = "123456" };
            command.SetUserId(userId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(AuthErrors.TwoFactorNotEnabled());
        }

        [Fact]
        public async Task Handle_WithoutTwoFactorEnabled_ShouldReturnTwoFactorNotEnabledError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new Disable2FaCommand { Code = "123456" };
            command.SetUserId(userId);
            var user = CreateValidUser();
            // User has no 2FA enabled

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(AuthErrors.TwoFactorNotEnabled());
        }

        [Fact]
        public async Task Handle_WithValidCode_ShouldSaveChangesToDatabase()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var user = CreateValidUserWith2FA();
            var validCode = GenerateValidTotpCode(user.TwoFactorSecretKey!);
            var command = new Disable2FaCommand { Code = validCode };
            command.SetUserId(userId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _userRepositoryMock.Verify(
                x => x.UpdateAsync(user, It.IsAny<CancellationToken>()),
                Times.Once);

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }

    #endregion

    #region GetRecoveryCodesCommandHandler Tests

    public class GetRecoveryCodesCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly GetRecoveryCodesCommandHandler _handler;

        public GetRecoveryCodesCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();

            _handler = new GetRecoveryCodesCommandHandler(_userRepositoryMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidUser_ShouldReturnRecoveryCodes()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new GetRecoveryCodesCommand(userId);
            var user = CreateValidUserWith2FA();
            var expectedCodes = new List<string> { "code1", "code2", "code3", "code4", "code5" };
            user.EnableTwoFactor("secret", JsonSerializer.Serialize(expectedCodes));

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().BeEquivalentTo(expectedCodes);
        }

        [Fact]
        public async Task Handle_WithNonExistentUser_ShouldReturnRecoveryCodesNotFoundError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new GetRecoveryCodesCommand(userId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(AuthErrors.RecoveryCodesNotFound());
        }

        [Fact]
        public async Task Handle_WithoutRecoveryCodes_ShouldReturnRecoveryCodesNotFoundError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new GetRecoveryCodesCommand(userId);
            var user = CreateValidUser();
            // User has no recovery codes

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(AuthErrors.RecoveryCodesNotFound());
        }
    }

    #endregion

    #region RegenerateRecoveryCodesCommandHandler Tests

    public class RegenerateRecoveryCodesCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<ITwoFactorService> _twoFactorServiceMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly RegenerateRecoveryCodesCommandHandler _handler;

        public RegenerateRecoveryCodesCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _twoFactorServiceMock = new Mock<ITwoFactorService>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new RegenerateRecoveryCodesCommandHandler(
                _userRepositoryMock.Object,
                _twoFactorServiceMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidUser_ShouldRegenerateRecoveryCodes()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RegenerateRecoveryCodesCommand(userId);
            var user = CreateValidUserWith2FA();
            var newRecoveryCodes = new string[] { "new1", "new2", "new3", "new4", "new5", "new6", "new7", "new8", "new9", "new10" };

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _twoFactorServiceMock
                .Setup(x => x.GenerateRecoveryCodes(10))
                .Returns(newRecoveryCodes);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().BeEquivalentTo(newRecoveryCodes);
        }

        [Fact]
        public async Task Handle_WithNonExistentUser_ShouldReturnTwoFactorNotEnabledError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RegenerateRecoveryCodesCommand(userId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(AuthErrors.TwoFactorNotEnabled());
        }

        [Fact]
        public async Task Handle_WithoutTwoFactorEnabled_ShouldReturnTwoFactorNotEnabledError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RegenerateRecoveryCodesCommand(userId);
            var user = CreateValidUser();
            // User doesn't have 2FA enabled

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(AuthErrors.TwoFactorNotEnabled());
        }

        [Fact]
        public async Task Handle_WithValidUser_ShouldGenerate10RecoveryCodes()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RegenerateRecoveryCodesCommand(userId);
            var user = CreateValidUserWith2FA();
            var newRecoveryCodes = Enumerable.Range(1, 10).Select(i => $"code{i}").ToArray();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _twoFactorServiceMock
                .Setup(x => x.GenerateRecoveryCodes(10))
                .Returns(newRecoveryCodes);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _twoFactorServiceMock.Verify(
                x => x.GenerateRecoveryCodes(10),
                Times.Once);

            result.Value.Should().HaveCount(10);
        }

        [Fact]
        public async Task Handle_WithValidUser_ShouldSaveChangesToDatabase()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RegenerateRecoveryCodesCommand(userId);
            var user = CreateValidUserWith2FA();
            var newRecoveryCodes = new string[] { "code1", "code2", "code3", "code4", "code5", "code6", "code7", "code8", "code9", "code10" };

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _twoFactorServiceMock
                .Setup(x => x.GenerateRecoveryCodes(10))
                .Returns(newRecoveryCodes);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _userRepositoryMock.Verify(
                x => x.UpdateAsync(user, It.IsAny<CancellationToken>()),
                Times.Once);

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task Handle_WithValidUser_ShouldReplaceOldRecoveryCodes()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RegenerateRecoveryCodesCommand(userId);
            var user = CreateValidUserWith2FA();
            var oldCodes = new List<string> { "old1", "old2", "old3" };
            user.EnableTwoFactor(user.TwoFactorSecretKey!, JsonSerializer.Serialize(oldCodes));

            var newRecoveryCodes = new string[] { "new1", "new2", "new3", "new4", "new5", "new6", "new7", "new8", "new9", "new10" };

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _twoFactorServiceMock
                .Setup(x => x.GenerateRecoveryCodes(10))
                .Returns(newRecoveryCodes);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().BeEquivalentTo(newRecoveryCodes);
            result.Value.Should().NotContain(oldCodes);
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

    private static User CreateValidUserWith2FA()
    {
        var user = CreateValidUser();
        var secretKey = "JBSWY3DPEHPK3PXP";
        var recoveryCodes = JsonSerializer.Serialize(new List<string> { "code1", "code2", "code3", "code4", "code5" });

        user.GenerateTwoFactorSecret(secretKey);
        user.EnableTwoFactor(secretKey, recoveryCodes);

        return user;
    }

    /// <summary>
    /// Generates a valid TOTP code for the given secret key.
    /// This is needed because the handler uses OtpNet directly for validation.
    /// </summary>
    private static string GenerateValidTotpCode(string secretKey)
    {
        var totp = new Totp(Base32Encoding.ToBytes(secretKey));
        return totp.ComputeTotp();
    }

    #endregion
}
