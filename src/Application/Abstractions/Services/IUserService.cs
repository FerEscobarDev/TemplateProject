using TemplateProject.Application.Users.Register;
using TemplateProject.Domain.Users;

namespace TemplateProject.Application.Abstractions.Services
{
    public interface IUserService
    {
        Task<User> RegisterUserAsync(RegisterUserCommand command);
    }
}
