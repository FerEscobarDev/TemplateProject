using FluentValidation;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.GetConfirmableUser;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Login;

public class LoginUserValidator : AbstractValidator<LoginUserCommand>
{
    public LoginUserValidator(IQueryHandler<ConfirmableUserQuery, ConfirmableUserResponse> queryHandler)
    {
        RuleFor(loginUserCommand => loginUserCommand.EmailOrUsername)
            .NotEmpty().WithMessage("Email or username is required.");

        RuleFor(loginUserCommand => loginUserCommand.EmailOrUsername)
            .MustAsync(async (command, emailOrUserName, context, cancellationToken) =>
            {
                var response = await queryHandler.Handle(new ConfirmableUserQuery(emailOrUserName), cancellationToken);
                context.RootContextData["confirmableUser"] = response;
                return response != null && response.IsSuccess && response.Value.Exist;
            })
            .WithMessage("Invalid credentials.")
            .When(x => !string.IsNullOrWhiteSpace(x.EmailOrUsername))
            .DependentRules(() => RuleFor(loginUserCommand => loginUserCommand.EmailOrUsername)
                .MustAsync((command, emailOrUserName, context, cancellationToken) =>
                {
                    if (!context.RootContextData.TryGetValue("confirmableUser", out var data) || data == null)
                        return Task.FromResult(true);
                    var response = (Result<ConfirmableUserResponse>)data;
                    return Task.FromResult(response != null && response.IsSuccess && response.Value.IsConfirmed);
                }).WithMessage("Email is not confirmed or does not exist."));

        RuleFor(loginUserCommand => loginUserCommand.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}
