using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.ConfirmEmail;
using TemplateProject.Application.Users.ForgotPassword;
using TemplateProject.Application.Users.Login;
using TemplateProject.Application.Users.Logout;
using TemplateProject.Application.Users.ManageTwoFactor;
using TemplateProject.Application.Users.RefreshToken;
using TemplateProject.Application.Users.Register;
using TemplateProject.Application.Users.ResendConfirmEmail;
using TemplateProject.Application.Users.ResetPassword;
using TemplateProject.Application.Users.Shared;
using TemplateProjectApi.Common.Extensions;
using TemplateProjectApi.Infrastructure;

namespace TemplateProjectApi.Controllers.Users
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(
        ICommandHandler<RegisterUserCommand, Guid> registerHandler,
        ICommandHandler<LoginUserCommand, AuthenticationResponse> loginHandler,
        ICommandHandler<RefreshTokenCommand, AuthenticationResponse> refreshTokenHandler,
        ICommandHandler<LogoutCommand> logoutHandler,
        ICommandHandler<ConfirmEmailCommand> confirmEmailHandler,
        ICommandHandler<ResendConfirmationEmailCommand> resendConfirmationEmailHandler,
        ICommandHandler<ForgotPasswordCommand> forgotPasswordHandler,
        ICommandHandler<ResetPasswordCommand> resetPasswordHandler,
        ICommandHandler<GenerateTwoFactorQrCodeCommand, GenerateTwoFactorQrCodeResponse> generateTwoFactorQrCodeHandler,
        ICommandHandler<Enable2FaCommand> enable2FaHandler,
        ICommandHandler<Disable2FaCommand> disable2FaHandler,
        ICommandHandler<RegenerateRecoveryCodesCommand, IEnumerable<string>> regenerateRecoveryCodesHandler,
        ICommandHandler<GetRecoveryCodesCommand, IEnumerable<string>> getRecoveryCodesHandler)
        : Controller
    {
        [HttpPost("register")]
        public async Task<IResult> Register([FromBody] RegisterUserCommand command, CancellationToken cancellationToken)
        {
            var result = await registerHandler.Handle(command, cancellationToken);
            return result.Match(Results.Ok, CustomResult.Problem);
            //return CreatedAtAction(nameof(Register), new { id = result }, result);
        }

        [HttpPost("login")]
        public async Task<IResult> Login([FromBody] LoginUserCommand command, CancellationToken cancellationToken)
        {
            var result = await loginHandler.Handle(command, cancellationToken);
            return result.Match(Results.Ok, CustomResult.Problem);
        }

        [HttpPost("refresh")]
        public async Task<IResult> Refresh([FromBody] RefreshTokenCommand command, CancellationToken cancellationToken)
        {
            var result = await refreshTokenHandler.Handle(command, cancellationToken);
            return result.Match(Results.Ok, CustomResult.Problem);
        }

        [HttpPost("logout")]
        public async Task<IResult> Logout([FromBody] LogoutCommand command, CancellationToken cancellationToken)
        {
            var result = await logoutHandler.Handle(command, cancellationToken);
            return result.Match(Results.NoContent, CustomResult.Problem);
        }

        [HttpPost("confirm-email")]
        public async Task<IResult> ConfirmEmail([FromBody] ConfirmEmailCommand command, CancellationToken cancellationToken)
        {
            var result = await confirmEmailHandler.Handle(command, cancellationToken);
            return result.Match(Results.NoContent, CustomResult.Problem);
        }

        [HttpPost("resend-confirmation")]
        public async Task<IResult> ResendConfirmation([FromBody] ResendConfirmationEmailCommand command, CancellationToken cancellationToken)
        {
            var result = await resendConfirmationEmailHandler.Handle(command, cancellationToken);
            return result.Match(Results.NoContent, CustomResult.Problem);
        }

        [HttpPost("forgot-password")]
        public async Task<IResult> ForgotPassword([FromBody] ForgotPasswordCommand command, CancellationToken cancellationToken)
        {
            var result = await forgotPasswordHandler.Handle(command, cancellationToken);
            return result.Match(Results.NoContent, CustomResult.Problem);
        }

        [HttpPost("reset-password")]
        public async Task<IResult> ResetPassword([FromBody] ResetPasswordCommand command, CancellationToken cancellationToken)
        {
            var result = await resetPasswordHandler.Handle(command, cancellationToken);
            return result.Match(Results.NoContent, CustomResult.Problem);
        }

        [HttpPost("2fa/setup")]
        [Authorize]
        public async Task<IResult> SetupTwoFactor(CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            var result = await generateTwoFactorQrCodeHandler.Handle(new GenerateTwoFactorQrCodeCommand(userId), cancellationToken);
            return result.Match(Results.Ok, CustomResult.Problem);
        }

        [Authorize]
        [HttpPost("manage/2fa/enable")]
        public async Task<IResult> Enable2Fa([FromBody] Enable2FaCommand command, CancellationToken cancellationToken)
        {
            command.SetUserId(User.GetUserId());
            var result = await enable2FaHandler.Handle(command, cancellationToken);
            return result.Match(Results.NoContent, CustomResult.Problem);
        }

        [Authorize]
        [HttpPost("manage/2fa/disable")]
        public async Task<IResult> Disable2Fa([FromBody] Disable2FaCommand command, CancellationToken cancellationToken)
        {
            command.SetUserId(User.GetUserId());
            var result = await disable2FaHandler.Handle(command, cancellationToken);
            return result.Match(Results.NoContent, CustomResult.Problem);
        }

        [Authorize]
        [HttpPost("manage/2fa/recovery-codes")]
        public async Task<IResult> RegenerateRecoveryCodes(CancellationToken cancellationToken)
        {
            var regenerateRecoveriCodesCommand = new RegenerateRecoveryCodesCommand(User.GetUserId());
            var result = await regenerateRecoveryCodesHandler.Handle(regenerateRecoveriCodesCommand, cancellationToken);
            return result.Match(Results.Ok, CustomResult.Problem);
        }

        [Authorize]
        [HttpGet("manage/2fa/recovery-codes")]
        public async Task<IResult> GetRecoveryCodes(CancellationToken cancellationToken)
        {
            var getRecoveryCodesCommand = new GetRecoveryCodesCommand(User.GetUserId());
            var result = await getRecoveryCodesHandler.Handle(getRecoveryCodesCommand, cancellationToken);
            return result.Match(Results.Ok, CustomResult.Problem);
        }
    }
}
