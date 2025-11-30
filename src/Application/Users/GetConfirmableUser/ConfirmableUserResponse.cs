namespace TemplateProject.Application.Users.GetConfirmableUser;

public sealed record class ConfirmableUserResponse(bool Exist, bool IsConfirmed);
