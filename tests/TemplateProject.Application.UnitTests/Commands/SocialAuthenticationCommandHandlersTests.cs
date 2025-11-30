using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using TemplateProject.Application.Abstractions.Configuration;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.SocialAuth.GoogleLogin;
using TemplateProject.Application.Users.SocialAuth.LinkExternalProvider;
using TemplateProject.Application.Users.SocialAuth.UnlinkExternalProvider;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Comprehensive unit tests for Social Authentication command handlers.
/// Tests OAuth integration including:
/// - Google login with new and existing users
/// - External provider linking with validation
/// - External provider unlinking with safety checks
/// - Domain service integration for social auth business rules
/// </summary>
public sealed class SocialAuthenticationCommandHandlersTests
{
    #region GoogleLoginCommandHandler Tests

    public class GoogleLoginCommandHandlerTests
    {
        private readonly Mock<IGoogleAuthService> _googleAuthServiceMock;
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IRefreshTokensRepository> _refreshTokensRepositoryMock;
        private readonly Mock<ISocialAuthenticationDomainService> _socialAuthDomainServiceMock;
        private readonly Mock<ICryptographyService> _cryptographyServiceMock;
        private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IOptions<JwtOptions>> _jwtOptionsMock;
        private readonly GoogleLoginCommandHandler _handler;

        public GoogleLoginCommandHandlerTests()
        {
            _googleAuthServiceMock = new Mock<IGoogleAuthService>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _refreshTokensRepositoryMock = new Mock<IRefreshTokensRepository>();
            _socialAuthDomainServiceMock = new Mock<ISocialAuthenticationDomainService>();
            _cryptographyServiceMock = new Mock<ICryptographyService>();
            _jwtTokenServiceMock = new Mock<IJwtTokenService>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _jwtOptionsMock = new Mock<IOptions<JwtOptions>>();

            _jwtOptionsMock.Setup(x => x.Value).Returns(new JwtOptions
            {
                RefreshTokenExpirationDays = 30,
                SecretKey = "test-secret-key",
                Issuer = "test",
                Audience = "test",
                AccessTokenExpirationMinutes = 15
            });

            _handler = new GoogleLoginCommandHandler(
                _googleAuthServiceMock.Object,
                _userRepositoryMock.Object,
                _refreshTokensRepositoryMock.Object,
                _socialAuthDomainServiceMock.Object,
                _cryptographyServiceMock.Object,
                _jwtTokenServiceMock.Object,
                _unitOfWorkMock.Object,
                _jwtOptionsMock.Object);
        }

        [Fact]
        public async Task Handle_WithNewUser_ShouldCreateUserAndReturnTokens()
        {
            // Arrange
            var command = CreateGoogleLoginCommand();
            var googleUserInfo = CreateGoogleUserInfo();

            SetupGoogleValidation(googleUserInfo);
            SetupNewUserCreation(googleUserInfo);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().NotBeNull();
            result.Value.AccessToken.Should().NotBeNullOrEmpty();
            result.Value.RefreshToken.Should().NotBeNullOrEmpty();
            result.Value.ExpiresIn.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task Handle_WithInvalidGoogleToken_ShouldReturnValidationError()
        {
            // Arrange
            var command = CreateGoogleLoginCommand();
            var validationError = Error.Validation("Google.InvalidToken", "Invalid Google ID token");

            _googleAuthServiceMock
                .Setup(x => x.ValidateIdTokenAsync(command.GoogleIdToken, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Failure<GoogleUserInfo>(validationError));

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(validationError);
        }

        [Fact]
        public async Task Handle_WithExistingUserNoProvider_ShouldLinkProviderAndReturnTokens()
        {
            // Arrange
            var command = CreateGoogleLoginCommand();
            var googleUserInfo = CreateGoogleUserInfo();
            var existingUser = CreateValidUser();

            SetupGoogleValidation(googleUserInfo);
            SetupExistingUserWithoutProvider(existingUser, googleUserInfo);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Value.Should().NotBeNull();
        }

        [Fact]
        public async Task Handle_WithNewUser_ShouldAutoConfirmEmail()
        {
            // Arrange
            var command = CreateGoogleLoginCommand();
            var googleUserInfo = CreateGoogleUserInfo();

            SetupGoogleValidation(googleUserInfo);
            SetupNewUserCreation(googleUserInfo);

            User? capturedUser = null;
            _userRepositoryMock
                .Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
                .Callback<User, CancellationToken>((user, _) => capturedUser = user)
                .Returns(Task.CompletedTask);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            capturedUser.Should().NotBeNull();
            capturedUser!.EmailConfirmed.Should().BeTrue();
        }

        private void SetupGoogleValidation(GoogleUserInfo googleUserInfo)
        {
            _googleAuthServiceMock
                .Setup(x => x.ValidateIdTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Success(googleUserInfo));
        }

        private void SetupNewUserCreation(GoogleUserInfo googleUserInfo)
        {
            _userRepositoryMock
                .Setup(x => x.GetByEmailOrUsernameAsync(googleUserInfo.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            var email = Email.Create(googleUserInfo.Email).Value;
            var personName = PersonName.Create(googleUserInfo.FirstName, googleUserInfo.LastName!).Value;
            var userName = UserName.Create("googleuser").Value;

            _socialAuthDomainServiceMock
                .Setup(x => x.PrepareUserCreationFromOAuth(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<ExternalProvider>()))
                .ReturnsAsync(Result.Success((email, personName, userName)));

            _cryptographyServiceMock
                .Setup(x => x.GenerateSecureToken())
                .Returns("secure-token");

            _cryptographyServiceMock
                .Setup(x => x.Hash(It.IsAny<string>()))
                .Returns("hashed-token");

            _jwtTokenServiceMock
                .Setup(x => x.GenerateAccessToken(It.IsAny<User>()))
                .Returns("jwt-access-token");

            _jwtTokenServiceMock
                .Setup(x => x.GetExpirationSeconds())
                .Returns(900);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
        }

        private void SetupExistingUserWithoutProvider(User user, GoogleUserInfo googleUserInfo)
        {
            _userRepositoryMock
                .Setup(x => x.GetByEmailOrUsernameAsync(googleUserInfo.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _socialAuthDomainServiceMock
                .Setup(x => x.ValidateProviderLinking(user, It.IsAny<ExternalProvider>()))
                .Returns(Result.Success());

            _cryptographyServiceMock
                .Setup(x => x.GenerateSecureToken())
                .Returns("secure-token");

            _cryptographyServiceMock
                .Setup(x => x.Hash(It.IsAny<string>()))
                .Returns("hashed-token");

            _jwtTokenServiceMock
                .Setup(x => x.GenerateAccessToken(user))
                .Returns("jwt-access-token");

            _jwtTokenServiceMock
                .Setup(x => x.GetExpirationSeconds())
                .Returns(900);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
        }
    }

    #endregion

    #region LinkExternalProviderCommandHandler Tests

    public class LinkExternalProviderCommandHandlerTests
    {
        private readonly Mock<IGoogleAuthService> _googleAuthServiceMock;
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<ISocialAuthenticationDomainService> _socialAuthDomainServiceMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly LinkExternalProviderCommandHandler _handler;

        public LinkExternalProviderCommandHandlerTests()
        {
            _googleAuthServiceMock = new Mock<IGoogleAuthService>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _socialAuthDomainServiceMock = new Mock<ISocialAuthenticationDomainService>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new LinkExternalProviderCommandHandler(
                _googleAuthServiceMock.Object,
                _userRepositoryMock.Object,
                _socialAuthDomainServiceMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidGoogleProvider_ShouldLinkSuccessfully()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new LinkExternalProviderCommand
            {
                UserId = userId,
                ProviderName = "google",
                GoogleIdToken = "google-id-token"
            };

            var user = CreateValidUser();
            var googleUserInfo = CreateGoogleUserInfo();

            SetupSuccessfulGoogleLinking(user, googleUserInfo, userId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithNonExistentUser_ShouldReturnNotFoundError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new LinkExternalProviderCommand
            {
                UserId = userId,
                ProviderName = "google",
                GoogleIdToken = "token"
            };

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.NotFound(userId));
        }

        [Fact]
        public async Task Handle_WithUnsupportedProvider_ShouldReturnValidationError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new LinkExternalProviderCommand
            {
                UserId = userId,
                ProviderName = "facebook",
                GoogleIdToken = "token"
            };

            var user = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("SocialAuth.UnsupportedProvider");
        }

        [Fact]
        public async Task Handle_WithoutGoogleToken_ShouldReturnValidationError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new LinkExternalProviderCommand
            {
                UserId = userId,
                ProviderName = "google",
                GoogleIdToken = "" // Empty token
            };

            var user = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("SocialAuth.TokenRequired");
        }

        private void SetupSuccessfulGoogleLinking(User user, GoogleUserInfo googleUserInfo, Guid userId)
        {
            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _googleAuthServiceMock
                .Setup(x => x.ValidateIdTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Success(googleUserInfo));

            _socialAuthDomainServiceMock
                .Setup(x => x.ValidateSocialLoginAttempt(
                    It.IsAny<ExternalProvider>(),
                    It.IsAny<string>(),
                    It.IsAny<Email>()))
                .Returns(Result.Success());

            _socialAuthDomainServiceMock
                .Setup(x => x.ValidateProviderLinking(user, It.IsAny<ExternalProvider>()))
                .Returns(Result.Success());

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
        }
    }

    #endregion

    #region UnlinkExternalProviderCommandHandler Tests

    public class UnlinkExternalProviderCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<ISocialAuthenticationDomainService> _socialAuthDomainServiceMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly UnlinkExternalProviderCommandHandler _handler;

        public UnlinkExternalProviderCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _socialAuthDomainServiceMock = new Mock<ISocialAuthenticationDomainService>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new UnlinkExternalProviderCommandHandler(
                _userRepositoryMock.Object,
                _socialAuthDomainServiceMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithLinkedProvider_ShouldUnlinkSuccessfully()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new UnlinkExternalProviderCommand
            {
                UserId = userId,
                ProviderName = "Google",
                ProviderId = "google-provider-id"
            };

            var user = CreateUserWithLinkedProvider();

            SetupSuccessfulUnlinking(user, userId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithNonExistentUser_ShouldReturnNotFoundError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new UnlinkExternalProviderCommand
            {
                UserId = userId,
                ProviderName = "Google",
                ProviderId = "provider-id"
            };

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.NotFound(userId));
        }

        [Fact]
        public async Task Handle_WithNonLinkedProvider_ShouldReturnNotLinkedError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new UnlinkExternalProviderCommand
            {
                UserId = userId,
                ProviderName = "Google",
                ProviderId = "non-existent-provider-id"
            };

            var user = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.ExternalIdentity.NotLinked());
        }

        private void SetupSuccessfulUnlinking(User user, Guid userId)
        {
            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _socialAuthDomainServiceMock
                .Setup(x => x.ValidateProviderUnlinking(user, It.IsAny<bool>(), It.IsAny<int>()))
                .Returns(Result.Success());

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

    private static User CreateUserWithLinkedProvider()
    {
        var user = CreateValidUser();
        var provider = ExternalProvider.CreateGoogle("google-provider-id").Value;
        var externalIdentity = ExternalIdentity.Link(
            user.Id,
            provider,
            "user@example.com",
            "Test User").Value;

        user.LinkExternalProvider(externalIdentity);

        return user;
    }

    private static GoogleLoginCommand CreateGoogleLoginCommand()
    {
        return new GoogleLoginCommand
        {
            GoogleIdToken = "google-id-token",
            IpAddress = "127.0.0.1",
            DeviceType = "Mobile",
            OperatingSystem = "Android",
            Browser = "Chrome",
            UserAgent = "Mozilla/5.0"
        };
    }

    private static GoogleUserInfo CreateGoogleUserInfo()
    {
        return new GoogleUserInfo
        {
            GoogleId = "google-user-123",
            Email = "googleuser@example.com",
            FirstName = "Google",
            LastName = "User",
            FullName = "Google User",
            EmailVerified = true
        };
    }

    #endregion
}
