using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.Entities;

/// <summary>
/// Unit tests for User entity external provider management functionality.
/// </summary>
public class UserExternalProviderTests
{
    private User CreateValidUser()
    {
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "$2a$11$hashedpassword").Value;
        user.ConfirmEmail();
        user.ClearDomainEvents();
        return user;
    }

    private ExternalProvider CreateValidExternalProvider(string providerName = "google", string providerId = "123456")
    {
        return ExternalProvider.Create(providerName, providerId, providerName.ToUpper()).Value;
    }

    private ExternalIdentity CreateValidExternalIdentity(Guid userId, string providerName = "google", string providerId = "123456")
    {
        var provider = CreateValidExternalProvider(providerName, providerId);
        return ExternalIdentity.Link(userId, provider, "external@example.com", "External User").Value;
    }

    #region LinkExternalProvider Tests

    [Fact]
    public void LinkExternalProvider_WithValidProvider_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var externalIdentity = CreateValidExternalIdentity(user.Id);

        // Act
        var result = user.LinkExternalProvider(externalIdentity);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.ExternalIdentities.Should().HaveCount(1);
    }

    [Fact]
    public void LinkExternalProvider_WithNullProvider_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.LinkExternalProvider(null!);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.ExternalIdentity.ProviderRequired");
    }

    [Fact]
    public void LinkExternalProvider_ToInactiveUser_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();
        var externalIdentity = CreateValidExternalIdentity(user.Id);

        // Act
        var result = user.LinkExternalProvider(externalIdentity);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.ExternalProvider.InactiveUser");
    }

    [Fact]
    public void LinkExternalProvider_WithUnconfirmedEmail_ShouldReturnFailure()
    {
        // Arrange
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "$2a$11$hashedpassword").Value;
        var externalIdentity = CreateValidExternalIdentity(user.Id);

        // Act
        var result = user.LinkExternalProvider(externalIdentity);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.ExternalProvider.EmailNotConfirmed");
    }

    [Fact]
    public void LinkExternalProvider_AlreadyLinked_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var externalIdentity1 = CreateValidExternalIdentity(user.Id, "google", "123456");
        var externalIdentity2 = CreateValidExternalIdentity(user.Id, "google", "123456");
        user.LinkExternalProvider(externalIdentity1);

        // Act
        var result = user.LinkExternalProvider(externalIdentity2);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.ExternalIdentity.AlreadyLinked");
    }

    [Fact]
    public void LinkExternalProvider_DifferentProviders_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var googleIdentity = CreateValidExternalIdentity(user.Id, "google", "123456");
        var facebookIdentity = CreateValidExternalIdentity(user.Id, "facebook", "789012");

        // Act
        user.LinkExternalProvider(googleIdentity);
        user.LinkExternalProvider(facebookIdentity);

        // Assert
        user.ExternalIdentities.Should().HaveCount(2);
        user.HasExternalProvider("google").Should().BeTrue();
        user.HasExternalProvider("facebook").Should().BeTrue();
    }

    #endregion

    #region UnlinkExternalProvider Tests

    [Fact]
    public void UnlinkExternalProvider_WithLinkedProvider_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var provider = CreateValidExternalProvider();
        var externalIdentity = CreateValidExternalIdentity(user.Id);
        user.LinkExternalProvider(externalIdentity);

        // Act
        var result = user.UnlinkExternalProvider(provider);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.HasExternalProvider("google").Should().BeFalse();
    }

    [Fact]
    public void UnlinkExternalProvider_WithNullProvider_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.UnlinkExternalProvider(null!);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.ExternalIdentity.ProviderRequired");
    }

    [Fact]
    public void UnlinkExternalProvider_WithInactiveUser_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var externalIdentity = CreateValidExternalIdentity(user.Id);
        user.LinkExternalProvider(externalIdentity);
        user.Deactivate();
        var provider = CreateValidExternalProvider();

        // Act
        var result = user.UnlinkExternalProvider(provider);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.ExternalProvider.InactiveUser");
    }

    [Fact]
    public void UnlinkExternalProvider_WithUnlinkedProvider_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var provider = CreateValidExternalProvider();

        // Act
        var result = user.UnlinkExternalProvider(provider);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.ExternalIdentity.NotLinked");
    }

    #endregion

    #region HasExternalProvider Tests

    [Fact]
    public void HasExternalProvider_WithLinkedProvider_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();
        var externalIdentity = CreateValidExternalIdentity(user.Id, "google");
        user.LinkExternalProvider(externalIdentity);

        // Act & Assert
        user.HasExternalProvider("google").Should().BeTrue();
    }

    [Fact]
    public void HasExternalProvider_WithUnlinkedProvider_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        var externalIdentity = CreateValidExternalIdentity(user.Id, "google");
        user.LinkExternalProvider(externalIdentity);

        // Act & Assert
        user.HasExternalProvider("facebook").Should().BeFalse();
    }

    [Fact]
    public void HasExternalProvider_WithNullProviderName_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.HasExternalProvider(null!).Should().BeFalse();
    }

    [Fact]
    public void HasExternalProvider_WithEmptyProviderName_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.HasExternalProvider("").Should().BeFalse();
    }

    [Fact]
    public void HasExternalProvider_IsCaseInsensitive()
    {
        // Arrange
        var user = CreateValidUser();
        var externalIdentity = CreateValidExternalIdentity(user.Id, "google");
        user.LinkExternalProvider(externalIdentity);

        // Act & Assert
        user.HasExternalProvider("GOOGLE").Should().BeTrue();
        user.HasExternalProvider("Google").Should().BeTrue();
        user.HasExternalProvider("google").Should().BeTrue();
    }

    [Fact]
    public void HasExternalProvider_AfterUnlinking_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        var provider = CreateValidExternalProvider();
        var externalIdentity = CreateValidExternalIdentity(user.Id);
        user.LinkExternalProvider(externalIdentity);
        user.UnlinkExternalProvider(provider);

        // Act & Assert
        user.HasExternalProvider("google").Should().BeFalse();
    }

    #endregion

    #region GetExternalProvider Tests

    [Fact]
    public void GetExternalProvider_WithLinkedProvider_ShouldReturnIdentity()
    {
        // Arrange
        var user = CreateValidUser();
        var externalIdentity = CreateValidExternalIdentity(user.Id, "google", "123456");
        user.LinkExternalProvider(externalIdentity);

        // Act
        var result = user.GetExternalProvider("google", "123456");

        // Assert
        result.Should().NotBeNull();
        result!.Provider.ProviderName.Should().Be("google");
        result.Provider.ProviderId.Should().Be("123456");
    }

    [Fact]
    public void GetExternalProvider_WithUnlinkedProvider_ShouldReturnNull()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.GetExternalProvider("google", "123456");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetExternalProvider_WithNullProviderName_ShouldReturnNull()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.GetExternalProvider(null!, "123456");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetExternalProvider_WithNullProviderId_ShouldReturnNull()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.GetExternalProvider("google", null!);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetExternalProvider_WithWrongProviderId_ShouldReturnNull()
    {
        // Arrange
        var user = CreateValidUser();
        var externalIdentity = CreateValidExternalIdentity(user.Id, "google", "123456");
        user.LinkExternalProvider(externalIdentity);

        // Act
        var result = user.GetExternalProvider("google", "999999");

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetActiveExternalProviders Tests

    [Fact]
    public void GetActiveExternalProviders_WithNoProviders_ShouldReturnEmptyCollection()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var activeProviders = user.GetActiveExternalProviders();

        // Assert
        activeProviders.Should().BeEmpty();
    }

    [Fact]
    public void GetActiveExternalProviders_WithLinkedProviders_ShouldReturnAllActiveProviders()
    {
        // Arrange
        var user = CreateValidUser();
        var googleIdentity = CreateValidExternalIdentity(user.Id, "google", "123456");
        var facebookIdentity = CreateValidExternalIdentity(user.Id, "facebook", "789012");
        user.LinkExternalProvider(googleIdentity);
        user.LinkExternalProvider(facebookIdentity);

        // Act
        var activeProviders = user.GetActiveExternalProviders();

        // Assert
        activeProviders.Should().HaveCount(2);
    }

    [Fact]
    public void GetActiveExternalProviders_WithUnlinkedProviders_ShouldExcludeUnlinkedProviders()
    {
        // Arrange
        var user = CreateValidUser();
        var googleProvider = CreateValidExternalProvider("google", "123456");
        var googleIdentity = CreateValidExternalIdentity(user.Id, "google", "123456");
        var facebookIdentity = CreateValidExternalIdentity(user.Id, "facebook", "789012");
        user.LinkExternalProvider(googleIdentity);
        user.LinkExternalProvider(facebookIdentity);
        user.UnlinkExternalProvider(googleProvider);

        // Act
        var activeProviders = user.GetActiveExternalProviders();

        // Assert
        activeProviders.Should().HaveCount(1);
        activeProviders.First().Provider.ProviderName.Should().Be("facebook");
    }

    [Fact]
    public void GetActiveExternalProviders_ShouldReturnReadOnlyCollection()
    {
        // Arrange
        var user = CreateValidUser();
        var externalIdentity = CreateValidExternalIdentity(user.Id);
        user.LinkExternalProvider(externalIdentity);

        // Act
        var activeProviders = user.GetActiveExternalProviders();

        // Assert
        activeProviders.Should().BeAssignableTo<IReadOnlyCollection<ExternalIdentity>>();
    }

    [Fact]
    public void GetActiveExternalProviders_ShouldBeOrderedByLinkedDate()
    {
        // Arrange
        var user = CreateValidUser();
        var googleIdentity = CreateValidExternalIdentity(user.Id, "google", "123456");
        user.LinkExternalProvider(googleIdentity);

        Thread.Sleep(10); // Small delay to ensure different timestamps

        var facebookIdentity = CreateValidExternalIdentity(user.Id, "facebook", "789012");
        user.LinkExternalProvider(facebookIdentity);

        // Act
        var activeProviders = user.GetActiveExternalProviders().ToList();

        // Assert
        activeProviders.Should().HaveCount(2);
        activeProviders[0].LinkedAt.Should().BeOnOrAfter(activeProviders[1].LinkedAt);
    }

    #endregion

    #region GetExternalProvidersCount Tests

    [Fact]
    public void GetExternalProvidersCount_WithNoProviders_ShouldReturnZero()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.GetExternalProvidersCount().Should().Be(0);
    }

    [Fact]
    public void GetExternalProvidersCount_WithLinkedProviders_ShouldReturnCorrectCount()
    {
        // Arrange
        var user = CreateValidUser();
        var googleIdentity = CreateValidExternalIdentity(user.Id, "google", "123456");
        var facebookIdentity = CreateValidExternalIdentity(user.Id, "facebook", "789012");
        user.LinkExternalProvider(googleIdentity);
        user.LinkExternalProvider(facebookIdentity);

        // Act & Assert
        user.GetExternalProvidersCount().Should().Be(2);
    }

    [Fact]
    public void GetExternalProvidersCount_WithUnlinkedProviders_ShouldExcludeUnlinkedProviders()
    {
        // Arrange
        var user = CreateValidUser();
        var googleProvider = CreateValidExternalProvider("google", "123456");
        var googleIdentity = CreateValidExternalIdentity(user.Id, "google", "123456");
        var facebookIdentity = CreateValidExternalIdentity(user.Id, "facebook", "789012");
        user.LinkExternalProvider(googleIdentity);
        user.LinkExternalProvider(facebookIdentity);
        user.UnlinkExternalProvider(googleProvider);

        // Act & Assert
        user.GetExternalProvidersCount().Should().Be(1);
    }

    #endregion

    #region CanUnlinkExternalProvider Tests

    [Fact]
    public void CanUnlinkExternalProvider_WithPassword_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.CanUnlinkExternalProvider().Should().BeTrue();
    }

    [Fact]
    public void CanUnlinkExternalProvider_WithMultipleProviders_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();
        var googleIdentity = CreateValidExternalIdentity(user.Id, "google", "123456");
        var facebookIdentity = CreateValidExternalIdentity(user.Id, "facebook", "789012");
        user.LinkExternalProvider(googleIdentity);
        user.LinkExternalProvider(facebookIdentity);

        // Act & Assert
        user.CanUnlinkExternalProvider().Should().BeTrue();
    }

    [Fact]
    public void CanUnlinkExternalProvider_WithNoPasswordAndOneProvider_ShouldReturnFalse()
    {
        // Arrange - Create user without password (simulating social-only account)
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "").Value; // Empty password hash
        user.ConfirmEmail();
        var externalIdentity = CreateValidExternalIdentity(user.Id);
        user.LinkExternalProvider(externalIdentity);

        // Act & Assert
        user.CanUnlinkExternalProvider().Should().BeFalse();
    }

    #endregion

    #region HasPassword Tests

    [Fact]
    public void HasPassword_WithPasswordSet_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.HasPassword().Should().BeTrue();
    }

    [Fact]
    public void HasPassword_WithEmptyPassword_ShouldReturnFalse()
    {
        // Arrange
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "").Value;

        // Act & Assert
        user.HasPassword().Should().BeFalse();
    }

    #endregion

    #region External Provider Management Workflow Tests

    [Fact]
    public void ExternalProviderWorkflow_CompleteFlow_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();
        var googleProvider = CreateValidExternalProvider("google", "123456");
        var facebookProvider = CreateValidExternalProvider("facebook", "789012");
        var googleIdentity = CreateValidExternalIdentity(user.Id, "google", "123456");
        var facebookIdentity = CreateValidExternalIdentity(user.Id, "facebook", "789012");

        // Act & Assert - Link Google
        user.LinkExternalProvider(googleIdentity).IsSuccess.Should().BeTrue();
        user.HasExternalProvider("google").Should().BeTrue();
        user.GetExternalProvidersCount().Should().Be(1);

        // Act & Assert - Link Facebook
        user.LinkExternalProvider(facebookIdentity).IsSuccess.Should().BeTrue();
        user.HasExternalProvider("facebook").Should().BeTrue();
        user.GetExternalProvidersCount().Should().Be(2);

        // Act & Assert - Get providers
        var activeProviders = user.GetActiveExternalProviders();
        activeProviders.Should().HaveCount(2);

        // Act & Assert - Unlink Google
        user.UnlinkExternalProvider(googleProvider).IsSuccess.Should().BeTrue();
        user.HasExternalProvider("google").Should().BeFalse();
        user.GetExternalProvidersCount().Should().Be(1);

        // Act & Assert - Verify Facebook still linked
        user.HasExternalProvider("facebook").Should().BeTrue();
    }

    [Fact]
    public void ExternalProviderManagement_RelinkAfterUnlink_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();
        var provider = CreateValidExternalProvider("google", "123456");
        var identity1 = CreateValidExternalIdentity(user.Id, "google", "123456");

        // Act & Assert - Link
        user.LinkExternalProvider(identity1).IsSuccess.Should().BeTrue();
        user.HasExternalProvider("google").Should().BeTrue();

        // Act & Assert - Unlink
        user.UnlinkExternalProvider(provider).IsSuccess.Should().BeTrue();
        user.HasExternalProvider("google").Should().BeFalse();

        // Act & Assert - Relink (should work with new identity)
        var identity2 = CreateValidExternalIdentity(user.Id, "google", "123456");
        user.LinkExternalProvider(identity2).IsSuccess.Should().BeTrue();
        user.HasExternalProvider("google").Should().BeTrue();
        user.GetExternalProvidersCount().Should().Be(1);
    }

    #endregion
}
