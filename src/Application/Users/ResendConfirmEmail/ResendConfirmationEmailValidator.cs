using FluentValidation;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.GetConfirmableUser;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.ResendConfirmEmail;

public class ResendConfirmationEmailValidator : AbstractValidator<ResendConfirmationEmailCommand>
{
    public ResendConfirmationEmailValidator(IQueryHandler<ConfirmableUserQuery, ConfirmableUserResponse> queryHandler)
    {
        RuleFor(resendConfirmationEmailCommand => resendConfirmationEmailCommand.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.");

        RuleFor(resendConfirmationEmailCommand => resendConfirmationEmailCommand.Email)
            .MustAsync(async (command, email, context, cancellationToken) =>
            {
                var response = await queryHandler.Handle(new ConfirmableUserQuery(email), cancellationToken);
                context.RootContextData["confirmableUser"] = response;
                return response != null && response.IsSuccess && response.Value.Exist;
            })
            .WithMessage("Invalid email.")
            .When(x => !string.IsNullOrWhiteSpace(x.Email))
            .DependentRules(() => RuleFor(resendConfirmationEmailCommand => resendConfirmationEmailCommand.Email)
                .MustAsync((command, emailOrUserName, context, cancellationToken) =>
                {
                    if (!context.RootContextData.TryGetValue("confirmableUser", out var data) || data == null)
                        return Task.FromResult(true);
                    var response = (Result<ConfirmableUserResponse>)data;
                    return Task.FromResult(response != null && response.IsSuccess && !response.Value.IsConfirmed);
                }).WithMessage("Email is already confirmed."));
    }
}
