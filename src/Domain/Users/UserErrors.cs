using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users;

public static class UserErrors
{
    public static Error NotFound(Guid userId) => Error.NotFound(
        "Users.NotFound",
        $"The user with the Id = '{userId}' was not found");

    public static Error Unauthorized() => Error.Unauthorized(
        "Users.Unauthorized",
        "You are not authorized to perform this action.");

    public static Error EmailAlreadyConfirmed() => Error.Conflict(
        "Users.EmailAlreadyConfirmed",
        "Email is already confirmed.");

    public static Error EmailNotConfirmed() => Error.Problem(
        "Users.EmailNotConfirmed",
        "Email must be confirmed to enable two-factor authentication.");

    public static Error TwoFactorAlreadyEnabled() => Error.Conflict(
        "Users.TwoFactorAlreadyEnabled",
        "Two-factor authentication is already enabled.");

    public static Error TwoFactorNotEnabled() => Error.Conflict(
        "Users.TwoFactorNotEnabled",
        "Two-factor authentication is not enabled.");

    public static Error InvalidRecoveryCode() => Error.Validation(
        "Users.InvalidRecoveryCode",
        "Invalid recovery code.");

    public static class Email
    {
        public static Error Empty() => Error.Problem(
            "Users.Email.Empty",
            "Email cannot be empty.");

        public static Error TooLong() => Error.Problem(
            "Users.Email.TooLong",
            "Email cannot be longer than 256 characters.");

        public static Error Invalid() => Error.Problem(
            "Users.Email.Invalid",
            "Email format is invalid.");
    }

    public static class UserName
    {
        public static Error Empty() => Error.Problem(
            "Users.UserName.Empty",
            "Username cannot be empty.");

        public static Error TooShort() => Error.Problem(
            "Users.UserName.TooShort",
            "Username must be at least 3 characters long.");

        public static Error TooLong() => Error.Problem(
            "Users.UserName.TooLong",
            "Username cannot be longer than 30 characters.");

        public static Error Invalid() => Error.Problem(
            "Users.UserName.Invalid",
            "Username can only contain letters, numbers, dots, underscores and hyphens.");
    }

    public static class PersonName
    {
        public static Error FirstNameEmpty() => Error.Problem(
            "Users.PersonName.FirstNameEmpty",
            "First name cannot be empty.");

        public static Error LastNameEmpty() => Error.Problem(
            "Users.PersonName.LastNameEmpty",
            "Last name cannot be empty.");

        public static Error FirstNameTooLong() => Error.Problem(
            "Users.PersonName.FirstNameTooLong",
            "First name cannot be longer than 50 characters.");

        public static Error LastNameTooLong() => Error.Problem(
            "Users.PersonName.LastNameTooLong",
            "Last name cannot be longer than 50 characters.");
    }

    public static class Role
    {
        public static Error NameEmpty() => Error.Problem(
            "Users.Role.NameEmpty",
            "Role name cannot be empty.");

        public static Error NameTooShort() => Error.Problem(
            "Users.Role.NameTooShort",
            "Role name must be at least 2 characters long.");

        public static Error NameTooLong() => Error.Problem(
            "Users.Role.NameTooLong",
            "Role name cannot be longer than 50 characters.");

        public static Error NameInvalid() => Error.Problem(
            "Users.Role.NameInvalid",
            "Role name can only contain letters, numbers, underscores and hyphens.");

        public static Error DescriptionEmpty() => Error.Problem(
            "Users.Role.DescriptionEmpty",
            "Role description cannot be empty.");

        public static Error DescriptionTooLong() => Error.Problem(
            "Users.Role.DescriptionTooLong",
            "Role description cannot be longer than 200 characters.");
    }

    public static class Permission
    {
        public static Error NameEmpty() => Error.Problem(
            "Users.Permission.NameEmpty",
            "Permission name cannot be empty.");

        public static Error NameTooShort() => Error.Problem(
            "Users.Permission.NameTooShort",
            "Permission name must be at least 3 characters long.");

        public static Error NameTooLong() => Error.Problem(
            "Users.Permission.NameTooLong",
            "Permission name cannot be longer than 100 characters.");

        public static Error NameInvalid() => Error.Problem(
            "Users.Permission.NameInvalid",
            "Permission name can only contain letters, numbers, underscores, dots and hyphens.");

        public static Error CategoryEmpty() => Error.Problem(
            "Users.Permission.CategoryEmpty",
            "Permission category cannot be empty.");

        public static Error CategoryTooLong() => Error.Problem(
            "Users.Permission.CategoryTooLong",
            "Permission category cannot be longer than 50 characters.");

        public static Error DescriptionEmpty() => Error.Problem(
            "Users.Permission.DescriptionEmpty",
            "Permission description cannot be empty.");

        public static Error DescriptionTooLong() => Error.Problem(
            "Users.Permission.DescriptionTooLong",
            "Permission description cannot be longer than 300 characters.");
    }

    public static class UserRole
    {
        public static Error InvalidUserId() => Error.Problem(
            "Users.UserRole.InvalidUserId",
            "User ID cannot be empty.");

        public static Error RoleRequired() => Error.Problem(
            "Users.UserRole.RoleRequired",
            "Role is required for assignment.");

        public static Error InvalidAssignedBy() => Error.Problem(
            "Users.UserRole.InvalidAssignedBy",
            "Assigned by user ID cannot be empty.");

        public static Error InvalidRevokedBy() => Error.Problem(
            "Users.UserRole.InvalidRevokedBy",
            "Revoked by user ID cannot be empty.");

        public static Error AlreadyRevoked() => Error.Problem(
            "Users.UserRole.AlreadyRevoked",
            "User role is already revoked.");

        public static Error CannotRevokeSystemRole() => Error.Problem(
            "Users.UserRole.CannotRevokeSystemRole",
            "Cannot revoke system roles.");
    }

    public static class DeviceInfo
    {
        public static Error DeviceTypeEmpty() => Error.Problem(
            "Users.DeviceInfo.DeviceTypeEmpty",
            "Device type cannot be empty.");

        public static Error OSEmpty() => Error.Problem(
            "Users.DeviceInfo.OSEmpty",
            "Operating system cannot be empty.");

        public static Error BrowserEmpty() => Error.Problem(
            "Users.DeviceInfo.BrowserEmpty",
            "Browser cannot be empty.");

        public static Error UserAgentEmpty() => Error.Problem(
            "Users.DeviceInfo.UserAgentEmpty",
            "User agent cannot be empty.");

        public static Error DeviceTypeTooLong() => Error.Problem(
            "Users.DeviceInfo.DeviceTypeTooLong",
            "Device type cannot be longer than 50 characters.");

        public static Error OSTooLong() => Error.Problem(
            "Users.DeviceInfo.OSTooLong",
            "Operating system cannot be longer than 100 characters.");

        public static Error BrowserTooLong() => Error.Problem(
            "Users.DeviceInfo.BrowserTooLong",
            "Browser cannot be longer than 100 characters.");

        public static Error UserAgentTooLong() => Error.Problem(
            "Users.DeviceInfo.UserAgentTooLong",
            "User agent cannot be longer than 500 characters.");
    }

    public static class SessionMetadata
    {
        public static Error IPAddressEmpty() => Error.Problem(
            "Users.SessionMetadata.IPAddressEmpty",
            "IP address cannot be empty.");

        public static Error IPAddressInvalid() => Error.Problem(
            "Users.SessionMetadata.IPAddressInvalid",
            "IP address format is invalid.");

        public static Error LocationTooLong() => Error.Problem(
            "Users.SessionMetadata.LocationTooLong",
            "Location cannot be longer than 200 characters.");

        public static Error CreatedAtInFuture() => Error.Problem(
            "Users.SessionMetadata.CreatedAtInFuture",
            "Session creation date cannot be in the future.");

        public static Error LastActivityBeforeCreation() => Error.Problem(
            "Users.SessionMetadata.LastActivityBeforeCreation",
            "Last activity cannot be before session creation.");

        public static Error LastActivityInFuture() => Error.Problem(
            "Users.SessionMetadata.LastActivityInFuture",
            "Last activity cannot be in the future.");
    }

    public static class SessionManagement
    {
        public static Error SuspiciousActivity() => Error.Problem(
            "Users.SessionManagement.SuspiciousActivity",
            "Suspicious session activity detected.");

        public static Error DeviceNotRecognized() => Error.Problem(
            "Users.SessionManagement.DeviceNotRecognized",
            "Device is not recognized or trusted.");

        public static Error TooManyConcurrentSessions() => Error.Problem(
            "Users.SessionManagement.TooManyConcurrentSessions",
            "Too many concurrent sessions from different devices.");

        public static Error RapidLocationChange() => Error.Problem(
            "Users.SessionManagement.RapidLocationChange",
            "Detected rapid location changes that may indicate account compromise.");

        public static Error UnusualDevicePattern() => Error.Problem(
            "Users.SessionManagement.UnusualDevicePattern",
            "Unusual device usage pattern detected.");

        public static Error SessionTimeout() => Error.Problem(
            "Users.SessionManagement.SessionTimeout",
            "Session has exceeded maximum allowed duration.");

        public static Error DeviceAccessDenied() => Error.Problem(
            "Users.SessionManagement.DeviceAccessDenied",
            "Device access denied based on security policies.");

        public static Error InvalidSessionState() => Error.Problem(
            "Users.SessionManagement.InvalidSessionState",
            "Session is in an invalid state for this operation.");
    }

    public static class ExternalProvider
    {
        public static Error ProviderNameEmpty() => Error.Problem(
            "Users.ExternalProvider.ProviderNameEmpty",
            "Provider name cannot be empty.");

        public static Error ProviderNameTooShort() => Error.Problem(
            "Users.ExternalProvider.ProviderNameTooShort",
            "Provider name must be at least 2 characters long.");

        public static Error ProviderNameTooLong() => Error.Problem(
            "Users.ExternalProvider.ProviderNameTooLong",
            "Provider name cannot be longer than 50 characters.");

        public static Error ProviderNameInvalid() => Error.Problem(
            "Users.ExternalProvider.ProviderNameInvalid",
            "Provider name can only contain letters, numbers, underscores and hyphens.");

        public static Error ProviderIdEmpty() => Error.Problem(
            "Users.ExternalProvider.ProviderIdEmpty",
            "Provider ID cannot be empty.");

        public static Error ProviderIdTooLong() => Error.Problem(
            "Users.ExternalProvider.ProviderIdTooLong",
            "Provider ID cannot be longer than 256 characters.");

        public static Error DisplayNameTooLong() => Error.Problem(
            "Users.ExternalProvider.DisplayNameTooLong",
            "Display name cannot be longer than 100 characters.");
    }

    public static class ExternalIdentity
    {
        public static Error InvalidUserId() => Error.Problem(
            "Users.ExternalIdentity.InvalidUserId",
            "User ID cannot be empty.");

        public static Error ProviderRequired() => Error.Problem(
            "Users.ExternalIdentity.ProviderRequired",
            "External provider is required.");

        public static Error EmailEmpty() => Error.Problem(
            "Users.ExternalIdentity.EmailEmpty",
            "External email cannot be empty.");

        public static Error EmailTooLong() => Error.Problem(
            "Users.ExternalIdentity.EmailTooLong",
            "External email cannot be longer than 256 characters.");

        public static Error AlreadyLinked() => Error.Conflict(
            "Users.ExternalIdentity.AlreadyLinked",
            "This external provider is already linked to the user.");

        public static Error NotLinked() => Error.NotFound(
            "Users.ExternalIdentity.NotLinked",
            "This external provider is not linked to the user.");

        public static Error ProviderAlreadyInUse() => Error.Conflict(
            "Users.ExternalIdentity.ProviderAlreadyInUse",
            "This external provider is already linked to another user account.");
    }
}
