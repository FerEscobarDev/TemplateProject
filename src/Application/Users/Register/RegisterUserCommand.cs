using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Register;

public sealed record class RegisterUserCommand : ICommand<Guid>
{
    public string FirstName { get; init; } = default!;
    public string LastName { get; init; } = default!;
    public string UserName { get; init; } = default!;
    public string Email { get; init; } = default!;
    public string Password { get; init; } = default!;
    public string ConfirmPassword { get; init; } = default!;
}
