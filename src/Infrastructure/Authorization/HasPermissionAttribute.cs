using Microsoft.AspNetCore.Authorization;

namespace TemplateProject.Infrastructure.Authorization;

/// <summary>
/// Authorization attribute that requires a specific permission to access a resource.
/// This attribute integrates with ASP.NET Core's authorization system and works
/// with the PermissionAuthorizationHandler to validate user permissions.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class HasPermissionAttribute : AuthorizeAttribute
{
    /// <summary>
    /// The name of the permission required to access the resource.
    /// This should match the permission names defined in the domain model.
    /// </summary>
    public string Permission { get; }

    /// <summary>
    /// Initializes a new instance of the HasPermissionAttribute.
    /// </summary>
    /// <param name="permission">The name of the permission required</param>
    /// <exception cref="ArgumentException">Thrown when permission is null or empty</exception>
    public HasPermissionAttribute(string permission) : base(policy: permission)
    {
        if (string.IsNullOrWhiteSpace(permission))
            throw new ArgumentException("Permission cannot be null or empty.", nameof(permission));

        Permission = permission;
    }
}
