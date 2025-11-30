using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.Roles.Commands;
using TemplateProject.Application.Users.Roles.Queries;
using TemplateProjectApi.Common.Extensions;
using TemplateProjectApi.Infrastructure;

namespace TemplateProjectApi.Controllers.Users;

[ApiController]
[Route("api/users/roles")]
[Authorize]
public class RolesController(
    ICommandHandler<AssignRoleCommand> assignRoleHandler,
    ICommandHandler<RevokeRoleCommand> revokeRoleHandler,
    ICommandHandler<GrantPermissionCommand> grantPermissionHandler,
    IQueryHandler<GetUserRolesQuery, UserRolesResponse> getUserRolesHandler,
    IQueryHandler<GetRolePermissionsQuery, RolePermissionsResponse> getRolePermissionsHandler)
    : ControllerBase
{
    [HttpPost("assign")]
    public async Task<IResult> AssignRole([FromBody] AssignRoleCommand command, CancellationToken cancellationToken)
    {
        var result = await assignRoleHandler.Handle(command, cancellationToken);
        return result.Match(Results.NoContent, CustomResult.Problem);
    }

    [HttpPost("revoke")]
    public async Task<IResult> RevokeRole([FromBody] RevokeRoleCommand command, CancellationToken cancellationToken)
    {
        var result = await revokeRoleHandler.Handle(command, cancellationToken);
        return result.Match(Results.NoContent, CustomResult.Problem);
    }

    [HttpPost("grant-permission")]
    public async Task<IResult> GrantPermission([FromBody] GrantPermissionCommand command, CancellationToken cancellationToken)
    {
        var result = await grantPermissionHandler.Handle(command, cancellationToken);
        return result.Match(Results.NoContent, CustomResult.Problem);
    }

    [HttpGet("{userId:guid}")]
    public async Task<IResult> GetUserRoles(Guid userId, CancellationToken cancellationToken)
    {
        var query = new GetUserRolesQuery(userId);
        var result = await getUserRolesHandler.Handle(query, cancellationToken);
        return result.Match(Results.Ok, CustomResult.Problem);
    }

    [HttpGet("{userId:guid}/permissions")]
    public async Task<IResult> GetRolePermissions(Guid userId, CancellationToken cancellationToken)
    {
        var query = new GetRolePermissionsQuery(userId);
        var result = await getRolePermissionsHandler.Handle(query, cancellationToken);
        return result.Match(Results.Ok, CustomResult.Problem);
    }
}
