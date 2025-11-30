using TemplateProject.Domain.Users.Events;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Entities;

/// <summary>
/// Entity representing a link between a user and an external OAuth provider.
/// Enables social authentication and account linking functionality.
/// </summary>
public sealed class ExternalIdentity : Entity
{
    private ExternalIdentity() { } // Constructor privado para EF Core

    private ExternalIdentity(
        Guid userId,
        ExternalProvider provider,
        string externalEmail,
        string? externalName)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Provider = provider;
        ExternalEmail = externalEmail;
        ExternalName = externalName;
        LinkedAt = DateTime.UtcNow;
        LastUsedAt = DateTime.UtcNow;
        IsActive = true;
    }

    /// <summary>
    /// Gets the ID of the user this external identity belongs to.
    /// </summary>
    public Guid UserId { get; private set; }

    /// <summary>
    /// Gets the external provider information (Google, Facebook, etc.).
    /// </summary>
    public ExternalProvider Provider { get; private set; } = default!;

    /// <summary>
    /// Gets the email address associated with the external provider.
    /// </summary>
    public string ExternalEmail { get; private set; } = default!;

    /// <summary>
    /// Gets the name associated with the external provider (optional).
    /// </summary>
    public string? ExternalName { get; private set; }

    /// <summary>
    /// Gets the date and time when this external identity was first linked.
    /// </summary>
    public DateTime LinkedAt { get; private set; }

    /// <summary>
    /// Gets the date and time when this external identity was last used for authentication.
    /// </summary>
    public DateTime LastUsedAt { get; private set; }

    /// <summary>
    /// Gets the date and time when this external identity was unlinked (if applicable).
    /// </summary>
    public DateTime? UnlinkedAt { get; private set; }

    /// <summary>
    /// Gets whether this external identity is currently active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Creates and links an external identity to a user.
    /// </summary>
    /// <param name="userId">The ID of the user to link the external identity to.</param>
    /// <param name="provider">The external provider information.</param>
    /// <param name="externalEmail">The email address from the external provider.</param>
    /// <param name="externalName">The name from the external provider (optional).</param>
    /// <returns>A Result containing the ExternalIdentity or an error.</returns>
    public static Result<ExternalIdentity> Link(
        Guid userId,
        ExternalProvider provider,
        string? externalEmail,
        string? externalName = null)
    {
        if (userId == Guid.Empty)
            return Result.Failure<ExternalIdentity>(UserErrors.ExternalIdentity.InvalidUserId());

        if (provider == null)
            return Result.Failure<ExternalIdentity>(UserErrors.ExternalIdentity.ProviderRequired());

        if (string.IsNullOrWhiteSpace(externalEmail))
            return Result.Failure<ExternalIdentity>(UserErrors.ExternalIdentity.EmailEmpty());

        externalEmail = externalEmail.Trim();

        if (externalEmail.Length > 256)
            return Result.Failure<ExternalIdentity>(UserErrors.ExternalIdentity.EmailTooLong());

        var externalIdentity = new ExternalIdentity(userId, provider, externalEmail, externalName);

        externalIdentity.RaiseDomainEvent(new ExternalProviderLinkedDomainEvent(
            externalIdentity.Id,
            userId,
            provider.ProviderName,
            provider.ProviderId,
            externalEmail));

        return Result.Success(externalIdentity);
    }

    /// <summary>
    /// Unlinks this external identity from the user.
    /// </summary>
    /// <returns>A Result indicating success or failure.</returns>
    public Result Unlink()
    {
        if (!IsActive)
            return Result.Failure(UserErrors.ExternalIdentity.NotLinked());

        IsActive = false;
        UnlinkedAt = DateTime.UtcNow;

        RaiseDomainEvent(new ExternalProviderUnlinkedDomainEvent(
            Id,
            UserId,
            Provider.ProviderName,
            Provider.ProviderId));

        return Result.Success();
    }

    /// <summary>
    /// Records that this external identity was used for authentication.
    /// </summary>
    public void RecordUsage()
    {
        LastUsedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Updates the external email and name if they have changed.
    /// </summary>
    /// <param name="newEmail">The new email from the external provider.</param>
    /// <param name="newName">The new name from the external provider (optional).</param>
    /// <returns>A Result indicating success or failure.</returns>
    public Result UpdateExternalInfo(string? newEmail, string? newName = null)
    {
        if (!IsActive)
            return Result.Failure(UserErrors.ExternalIdentity.NotLinked());

        if (string.IsNullOrWhiteSpace(newEmail))
            return Result.Failure(UserErrors.ExternalIdentity.EmailEmpty());

        newEmail = newEmail.Trim();

        if (newEmail.Length > 256)
            return Result.Failure(UserErrors.ExternalIdentity.EmailTooLong());

        ExternalEmail = newEmail;
        ExternalName = newName;

        return Result.Success();
    }

    /// <summary>
    /// Checks if this external identity is valid and can be used.
    /// </summary>
    public bool IsValid()
    {
        return IsActive && UnlinkedAt == null;
    }

    /// <summary>
    /// Gets the duration this external identity has been linked.
    /// </summary>
    public TimeSpan GetLinkDuration()
    {
        var endDate = UnlinkedAt ?? DateTime.UtcNow;
        return endDate - LinkedAt;
    }

    /// <summary>
    /// Gets the time since this external identity was last used.
    /// </summary>
    public TimeSpan GetTimeSinceLastUse()
    {
        return DateTime.UtcNow - LastUsedAt;
    }

    /// <summary>
    /// Checks if this external identity matches the given provider.
    /// </summary>
    public bool IsProvider(string providerName)
    {
        return Provider.ProviderName.Equals(providerName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks if this external identity belongs to a Google account.
    /// </summary>
    public bool IsGoogleProvider() => Provider.IsGoogle();

    /// <summary>
    /// Checks if this external identity belongs to a Facebook account.
    /// </summary>
    public bool IsFacebookProvider() => Provider.IsFacebook();

    /// <summary>
    /// Checks if this external identity belongs to a Microsoft account.
    /// </summary>
    public bool IsMicrosoftProvider() => Provider.IsMicrosoft();

    /// <summary>
    /// Gets a display string for this external identity.
    /// </summary>
    public string GetDisplayText() => $"{Provider.DisplayName} - {ExternalEmail}";
}
