using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TemplateProject.Infrastructure.Authorization;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.GetUserAuthenticate;
using TemplateProjectApi.Common.Extensions;
using TemplateProjectApi.Infrastructure;

namespace TemplateProjectApi.Controllers.Users
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController(IQueryHandler<GetUserAuthenticateByIdQuery, UserResponse> getUserByIdQueryHandler)
        : ControllerBase
    {
        [HttpGet]
        [Authorize]
        [Route("Authenticate")]
        public async Task<IResult> GetAuthenticate(CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            var commandQuery = new GetUserAuthenticateByIdQuery(userId);
            var result = await getUserByIdQueryHandler.Handle(commandQuery, cancellationToken);
            return result.Match(Results.Ok, CustomResult.Problem);
        }
    }
}
