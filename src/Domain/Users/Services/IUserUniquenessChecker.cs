namespace TemplateProject.Domain.Users.Services;

/// <summary>
/// Domain service para verificar unicidad de usuarios
/// </summary>
public interface IUserUniquenessChecker
{
    Task<bool> IsEmailUniqueAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> IsUserNameUniqueAsync(string userName, CancellationToken cancellationToken = default);
    Task<bool> IsEmailUniqueAsync(string email, Guid excludeUserId, CancellationToken cancellationToken = default);
    Task<bool> IsUserNameUniqueAsync(string userName, Guid excludeUserId, CancellationToken cancellationToken = default);
}
