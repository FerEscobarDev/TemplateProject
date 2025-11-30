using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.ManageTwoFactor;

public sealed class Disable2FaCommand : ICommand
{
    public required string Code { get; init; }
    public Guid UserId { get; private set; }

    public void SetUserId(Guid userId) => UserId = userId;
}
