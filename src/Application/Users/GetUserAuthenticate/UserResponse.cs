namespace TemplateProject.Application.Users.GetUserAuthenticate;

public sealed record class UserResponse(Guid Id, string FirstName, string LastName, string UserName, string Email);
