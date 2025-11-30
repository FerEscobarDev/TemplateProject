using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.Events;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users;

public sealed class User : AggregateRoot
{
    private readonly List<RefreshToken> _refreshTokens = new();
    private readonly List<UserRole> _userRoles = new();
    private readonly List<UserPermission> _userPermissions = new();
    private readonly List<ExternalIdentity> _externalIdentities = new();

    private User() { } // Constructor privado para EF Core

    private User(
        PersonName personName,
        UserName userName,
        Email email,
        string passwordHash)
    {
        Id = Guid.NewGuid();
        PersonName = personName;
        UserName = userName;
        Email = email;
        PasswordHash = passwordHash;
        EmailConfirmed = false;
        IsActive = true;
        TwoFactorEnabled = false;
        CreatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new UserRegisteredDomainEvent(
            Id,
            email.Value,
            personName.FirstName,
            personName.LastName));
    }

    public PersonName PersonName { get; private set; } = default!;
    public UserName UserName { get; private set; } = default!;
    public Email Email { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public bool EmailConfirmed { get; private set; }
    public bool IsActive { get; private set; }
    public bool TwoFactorEnabled { get; private set; }
    public string? TwoFactorSecretKey { get; private set; }
    public string? TwoFactorRecoveryCodes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();
    public IReadOnlyCollection<UserRole> UserRoles => _userRoles.AsReadOnly();
    public IReadOnlyCollection<UserPermission> UserPermissions => _userPermissions.AsReadOnly();
    public IReadOnlyCollection<ExternalIdentity> ExternalIdentities => _externalIdentities.AsReadOnly();

    // Métodos de Factory
    public static Result<User> Create(
        string firstName,
        string lastName,
        string userName,
        string email,
        string passwordHash)
    {
        var personNameResult = PersonName.Create(firstName, lastName);
        if (personNameResult.IsFailure)
            return Result.Failure<User>(personNameResult.Error);

        var userNameResult = UserName.Create(userName);
        if (userNameResult.IsFailure)
            return Result.Failure<User>(userNameResult.Error);

        var emailResult = Email.Create(email);
        if (emailResult.IsFailure)
            return Result.Failure<User>(emailResult.Error);

        return Result.Success(new User(
            personNameResult.Value,
            userNameResult.Value,
            emailResult.Value,
            passwordHash));
    }

    // Métodos de Comportamiento
    public Result ConfirmEmail()
    {
        if (EmailConfirmed)
            return Result.Failure(UserErrors.EmailAlreadyConfirmed());

        EmailConfirmed = true;
        RaiseDomainEvent(new UserEmailConfirmedDomainEvent(Id, Email.Value));

        return Result.Success();
    }

    public Result GenerateTwoFactorSecret(string secretKey)
    {
        if (TwoFactorEnabled)
            return Result.Failure(UserErrors.TwoFactorAlreadyEnabled());

        if (!EmailConfirmed)
            return Result.Failure(UserErrors.EmailNotConfirmed());

        TwoFactorSecretKey = secretKey;
        return Result.Success();
    }

    public Result EnableTwoFactor(string secretKey, string recoveryCodes)
    {
        if (TwoFactorEnabled)
            return Result.Failure(UserErrors.TwoFactorAlreadyEnabled());

        if (!EmailConfirmed)
            return Result.Failure(UserErrors.EmailNotConfirmed());

        TwoFactorEnabled = true;
        TwoFactorSecretKey = secretKey;
        TwoFactorRecoveryCodes = recoveryCodes;

        RaiseDomainEvent(new UserTwoFactorEnabledDomainEvent(Id, Email.Value));

        return Result.Success();
    }

    public Result DisableTwoFactor()
    {
        if (!TwoFactorEnabled)
            return Result.Failure(UserErrors.TwoFactorNotEnabled());

        TwoFactorEnabled = false;
        TwoFactorSecretKey = null;
        TwoFactorRecoveryCodes = null;

        return Result.Success();
    }

    public Result RegenerateRecoveryCodes(string newRecoveryCodes)
    {
        if (!TwoFactorEnabled)
            return Result.Failure(UserErrors.TwoFactorNotEnabled());

        if (string.IsNullOrWhiteSpace(newRecoveryCodes))
            return Result.Failure(Error.Problem("Users.TwoFactor.InvalidRecoveryCodes", "Recovery codes cannot be empty"));

        TwoFactorRecoveryCodes = newRecoveryCodes;
        return Result.Success();
    }

    public Result UseRecoveryCode(string newRecoveryCodes)
    {
        if (!TwoFactorEnabled)
            return Result.Failure(UserErrors.TwoFactorNotEnabled());

        TwoFactorRecoveryCodes = newRecoveryCodes;
        return Result.Success();
    }

    public Result<bool> ValidateCredentials(string password, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(password))
            return Result.Failure<bool>(Error.Problem("Users.Credentials.EmptyPassword", "Password cannot be empty"));

        if (string.IsNullOrWhiteSpace(passwordHash))
            return Result.Failure<bool>(Error.Problem("Users.Credentials.EmptyPasswordHash", "Password hash cannot be empty"));

        if (!IsActive)
            return Result.Failure<bool>(Error.Problem("Users.Credentials.InactiveUser", "Cannot validate credentials for inactive user"));

        if (!EmailConfirmed)
            return Result.Failure<bool>(Error.Problem("Users.Credentials.EmailNotConfirmed", "Cannot validate credentials for user with unconfirmed email"));

        // The actual password verification should be done by the infrastructure layer (IPasswordHasher)
        // This method validates the business rules for credential validation
        return Result.Success(true);
    }

    public Result<bool> CanResetPassword()
    {
        if (!IsActive)
            return Result.Failure<bool>(Error.Problem("Users.PasswordReset.InactiveUser", "Cannot reset password for inactive user"));

        if (!EmailConfirmed)
            return Result.Failure<bool>(Error.Problem("Users.PasswordReset.EmailNotConfirmed", "Cannot reset password for user with unconfirmed email"));

        return Result.Success(true);
    }

    public Result<string> UseRecoveryCodeSafely(string recoveryCode, IAuthenticationDomainService authDomainService)
    {
        if (!TwoFactorEnabled)
            return Result.Failure<string>(UserErrors.TwoFactorNotEnabled());

        var useResult = authDomainService.UseRecoveryCode(this, recoveryCode);
        if (useResult.IsFailure)
            return useResult;

        TwoFactorRecoveryCodes = useResult.Value;
        return Result.Success(useResult.Value);
    }

    public Result UpdatePassword(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            return Result.Failure(Error.Problem("Users.Password.Empty", "Password hash cannot be empty"));

        PasswordHash = newPasswordHash;
        return Result.Success();
    }

    public Result Deactivate()
    {
        if (!IsActive)
            return Result.Failure(Error.Problem("Users.AlreadyDeactivated", "User is already deactivated"));

        IsActive = false;
        return Result.Success();
    }

    public Result Activate()
    {
        if (IsActive)
            return Result.Failure(Error.Problem("Users.AlreadyActive", "User is already active"));

        IsActive = true;
        return Result.Success();
    }

    public void AddRefreshToken(RefreshToken refreshToken)
    {
        _refreshTokens.Add(refreshToken);
    }

    public Result RemoveRefreshToken(Guid tokenId)
    {
        var token = _refreshTokens.FirstOrDefault(rt => rt.Id == tokenId);
        if (token == null)
            return Result.Failure(Error.NotFound("RefreshToken.NotFound", "Refresh token not found"));

        _refreshTokens.Remove(token);
        return Result.Success();
    }

    // Role Management Methods
    public bool HasRole(Role role)
    {
        if (role == null)
            return false;

        return _userRoles.Any(ur => ur.IsValid() && ur.Role.Name.Equals(role.Name, StringComparison.OrdinalIgnoreCase));
    }

    public Result AssignRole(Role role, Guid assignedBy)
    {
        if (role == null)
            return Result.Failure(UserErrors.UserRole.RoleRequired());

        if (assignedBy == Guid.Empty)
            return Result.Failure(UserErrors.UserRole.InvalidAssignedBy());

        if (!IsActive)
            return Result.Failure(Error.Problem("Users.Role.InactiveUser", "Cannot assign roles to inactive users"));

        // Check if user already has this role
        if (HasRole(role))
            return Result.Failure(Error.Problem("Users.Role.AlreadyAssigned", $"User already has role '{role.Name}'"));

        var userRoleResult = UserRole.Assign(Id, role, assignedBy);
        if (userRoleResult.IsFailure)
            return Result.Failure(userRoleResult.Error);

        _userRoles.Add(userRoleResult.Value);

        return Result.Success();
    }

    public Result RevokeRole(Role role, Guid revokedBy)
    {
        if (role == null)
            return Result.Failure(UserErrors.UserRole.RoleRequired());

        if (revokedBy == Guid.Empty)
            return Result.Failure(UserErrors.UserRole.InvalidRevokedBy());

        var userRole = _userRoles.FirstOrDefault(ur => 
            ur.IsValid() && ur.Role.Name.Equals(role.Name, StringComparison.OrdinalIgnoreCase));

        if (userRole == null)
            return Result.Failure(Error.Problem("Users.Role.NotAssigned", $"User does not have role '{role.Name}'"));

        var revokeResult = userRole.Revoke(revokedBy);
        if (revokeResult.IsFailure)
            return revokeResult;

        return Result.Success();
    }

    public IReadOnlyCollection<Role> GetActiveRoles()
    {
        return _userRoles
            .Where(ur => ur.IsValid())
            .Select(ur => ur.Role)
            .ToList()
            .AsReadOnly();
    }

    // Permission Management Methods
    public bool HasPermission(Permission permission)
    {
        if (permission == null)
            return false;

        // Check direct permissions
        if (_userPermissions.Any(up => up.IsValid() && 
            up.Permission.Name.Equals(permission.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        // TODO: Check role-based permissions when role-permission mapping is implemented
        // For now, we only check direct permissions
        return false;
    }

    public Result GrantPermission(Permission permission, Guid grantedBy)
    {
        if (permission == null)
            return Result.Failure(Error.Problem("Users.Permission.PermissionRequired", "Permission is required"));

        if (grantedBy == Guid.Empty)
            return Result.Failure(Error.Problem("Users.Permission.InvalidGrantedBy", "Granted by user ID cannot be empty"));

        if (!IsActive)
            return Result.Failure(Error.Problem("Users.Permission.InactiveUser", "Cannot grant permissions to inactive users"));

        // Check if user already has this permission
        if (HasPermission(permission))
            return Result.Failure(Error.Problem("Users.Permission.AlreadyGranted", $"User already has permission '{permission.GetFullName()}'"));

        var userPermissionResult = UserPermission.Grant(Id, permission, grantedBy);
        if (userPermissionResult.IsFailure)
            return Result.Failure(userPermissionResult.Error);

        _userPermissions.Add(userPermissionResult.Value);

        return Result.Success();
    }

    public Result RevokePermission(Permission permission, Guid revokedBy)
    {
        if (permission == null)
            return Result.Failure(Error.Problem("Users.Permission.PermissionRequired", "Permission is required"));

        if (revokedBy == Guid.Empty)
            return Result.Failure(Error.Problem("Users.Permission.InvalidRevokedBy", "Revoked by user ID cannot be empty"));

        var userPermission = _userPermissions.FirstOrDefault(up => 
            up.IsValid() && up.Permission.Name.Equals(permission.Name, StringComparison.OrdinalIgnoreCase));

        if (userPermission == null)
            return Result.Failure(Error.Problem("Users.Permission.NotGranted", $"User does not have permission '{permission.GetFullName()}'"));

        var revokeResult = userPermission.Revoke(revokedBy);
        if (revokeResult.IsFailure)
            return revokeResult;

        return Result.Success();
    }

    public IReadOnlyCollection<Permission> GetEffectivePermissions()
    {
        // Get direct permissions
        var directPermissions = _userPermissions
            .Where(up => up.IsValid())
            .Select(up => up.Permission)
            .ToList();

        // TODO: Add role-based permissions when role-permission mapping is implemented
        // For now, we only return direct permissions

        return directPermissions.AsReadOnly();
    }

    // Session Management Methods
    public Result RevokeAllSessions(string? reason = null)
    {
        if (!IsActive)
            return Result.Failure(Error.Problem("Users.Session.InactiveUser", "Cannot revoke sessions for inactive user"));

        var activeSessions = _refreshTokens.Where(rt => rt.IsActive()).ToList();
        
        if (!activeSessions.Any())
            return Result.Success(); // No active sessions to revoke

        foreach (var session in activeSessions)
        {
            session.Revoke(reason ?? "All sessions revoked by user");
            
            // Raise domain event for each revoked session
            RaiseDomainEvent(new UserSessionRevokedDomainEvent(
                Id,
                session.Id,
                session.DeviceInfo.GetDisplayName(),
                session.SessionMetadata.IPAddress,
                reason ?? "All sessions revoked by user",
                false // Not the current session since we're revoking all
            ));
        }

        return Result.Success();
    }

    public Result RevokeSessionsExcept(DeviceInfo deviceToKeep, string? reason = null)
    {
        if (deviceToKeep == null)
            return Result.Failure(Error.Problem("Users.Session.InvalidDevice", "Device information cannot be null"));

        if (!IsActive)
            return Result.Failure(Error.Problem("Users.Session.InactiveUser", "Cannot revoke sessions for inactive user"));

        var activeSessions = _refreshTokens.Where(rt => rt.IsActive()).ToList();
        var sessionsToRevoke = activeSessions.Where(rt => !rt.DeviceInfo.Equals(deviceToKeep)).ToList();

        if (!sessionsToRevoke.Any())
            return Result.Success(); // No sessions to revoke

        foreach (var session in sessionsToRevoke)
        {
            session.Revoke(reason ?? "Session revoked except current device");
            
            // Raise domain event for each revoked session
            RaiseDomainEvent(new UserSessionRevokedDomainEvent(
                Id,
                session.Id,
                session.DeviceInfo.GetDisplayName(),
                session.SessionMetadata.IPAddress,
                reason ?? "Session revoked except current device",
                false // Not the current session since we're keeping one
            ));
        }

        return Result.Success();
    }

    public IReadOnlyCollection<RefreshToken> GetActiveSessions()
    {
        return _refreshTokens
            .Where(rt => rt.IsActive())
            .OrderByDescending(rt => rt.SessionMetadata.LastActivity)
            .ToList()
            .AsReadOnly();
    }

    public bool HasActiveSession(DeviceInfo device)
    {
        if (device == null)
            return false;

        return _refreshTokens.Any(rt => rt.IsActive() && rt.DeviceInfo.Equals(device));
    }

    public bool CanLogin() => IsActive && EmailConfirmed;

    public string GetFullName() => PersonName.GetFullName();

    // Security and Rate Limiting Methods
    public void RecordAccountLockout(string reason, string ipAddress, DateTime lockedUntil, int failedAttempts)
    {
        // Raise domain event for account lockout for monitoring and notifications
        RaiseDomainEvent(new UserAccountLockedDomainEvent(
            Id,
            Email,
            UserName,
            reason,
            ipAddress,
            lockedUntil,
            failedAttempts
        ));
    }

    // External Provider Management Methods
    public Result LinkExternalProvider(ExternalIdentity externalIdentity)
    {
        if (externalIdentity == null)
            return Result.Failure(UserErrors.ExternalIdentity.ProviderRequired());

        if (!IsActive)
            return Result.Failure(Error.Problem("Users.ExternalProvider.InactiveUser", "Cannot link external provider to inactive user"));

        if (!EmailConfirmed)
            return Result.Failure(Error.Problem("Users.ExternalProvider.EmailNotConfirmed", "Cannot link external provider to user with unconfirmed email"));

        // Check if provider is already linked
        var existingProvider = _externalIdentities.FirstOrDefault(ei =>
            ei.IsValid() &&
            ei.Provider.ProviderName.Equals(externalIdentity.Provider.ProviderName, StringComparison.OrdinalIgnoreCase) &&
            ei.Provider.ProviderId.Equals(externalIdentity.Provider.ProviderId, StringComparison.Ordinal));

        if (existingProvider != null)
            return Result.Failure(UserErrors.ExternalIdentity.AlreadyLinked());

        _externalIdentities.Add(externalIdentity);

        return Result.Success();
    }

    public Result UnlinkExternalProvider(ExternalProvider provider)
    {
        if (provider == null)
            return Result.Failure(UserErrors.ExternalIdentity.ProviderRequired());

        if (!IsActive)
            return Result.Failure(Error.Problem("Users.ExternalProvider.InactiveUser", "Cannot unlink external provider from inactive user"));

        var externalIdentity = _externalIdentities.FirstOrDefault(ei =>
            ei.IsValid() &&
            ei.Provider.ProviderName.Equals(provider.ProviderName, StringComparison.OrdinalIgnoreCase) &&
            ei.Provider.ProviderId.Equals(provider.ProviderId, StringComparison.Ordinal));

        if (externalIdentity == null)
            return Result.Failure(UserErrors.ExternalIdentity.NotLinked());

        var unlinkResult = externalIdentity.Unlink();
        if (unlinkResult.IsFailure)
            return unlinkResult;

        return Result.Success();
    }

    public bool HasExternalProvider(string providerName)
    {
        if (string.IsNullOrWhiteSpace(providerName))
            return false;

        return _externalIdentities.Any(ei =>
            ei.IsValid() &&
            ei.Provider.ProviderName.Equals(providerName, StringComparison.OrdinalIgnoreCase));
    }

    public ExternalIdentity? GetExternalProvider(string providerName, string providerId)
    {
        if (string.IsNullOrWhiteSpace(providerName) || string.IsNullOrWhiteSpace(providerId))
            return null;

        return _externalIdentities.FirstOrDefault(ei =>
            ei.IsValid() &&
            ei.Provider.ProviderName.Equals(providerName, StringComparison.OrdinalIgnoreCase) &&
            ei.Provider.ProviderId.Equals(providerId, StringComparison.Ordinal));
    }

    public IReadOnlyCollection<ExternalIdentity> GetActiveExternalProviders()
    {
        return _externalIdentities
            .Where(ei => ei.IsValid())
            .OrderByDescending(ei => ei.LinkedAt)
            .ToList()
            .AsReadOnly();
    }

    public int GetExternalProvidersCount()
    {
        return _externalIdentities.Count(ei => ei.IsValid());
    }

    public bool HasPassword()
    {
        return !string.IsNullOrWhiteSpace(PasswordHash);
    }

    public bool CanUnlinkExternalProvider()
    {
        // User must have either a password or at least 2 external providers
        return HasPassword() || GetExternalProvidersCount() > 1;
    }

    // Propiedades de compatibilidad para EF Core (temporary)
    public string FirstName => PersonName?.FirstName ?? string.Empty;
    public string LastName => PersonName?.LastName ?? string.Empty;
}
