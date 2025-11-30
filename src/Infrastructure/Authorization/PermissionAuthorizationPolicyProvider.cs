using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace TemplateProject.Infrastructure.Authorization;

/// <summary>
/// Authorization policy provider that creates dynamic policies for permission-based authorization.
/// This provider enables the HasPermissionAttribute to work by creating policies on-demand
/// for each required permission.
/// </summary>
public class PermissionAuthorizationPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _fallbackPolicyProvider;

    public PermissionAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options)
    {
        _fallbackPolicyProvider = new DefaultAuthorizationPolicyProvider(options);
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
    {
        return _fallbackPolicyProvider.GetDefaultPolicyAsync();
    }

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
    {
        return _fallbackPolicyProvider.GetFallbackPolicyAsync();
    }

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        // If this is a permission-based policy (any string that doesn't start with special prefixes)
        // create a dynamic policy with the permission requirement
        if (!string.IsNullOrWhiteSpace(policyName) && 
            !policyName.StartsWith("Bearer") && 
            !policyName.StartsWith("Cookies"))
        {
            var policy = new AuthorizationPolicyBuilder()
                .AddRequirements(new PermissionRequirement(policyName))
                .RequireAuthenticatedUser()
                .Build();

            return Task.FromResult<AuthorizationPolicy?>(policy);
        }

        // Fall back to default provider for other policies
        return _fallbackPolicyProvider.GetPolicyAsync(policyName);
    }
}
