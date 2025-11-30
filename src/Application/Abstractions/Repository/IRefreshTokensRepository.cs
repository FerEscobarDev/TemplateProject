using TemplateProject.Domain.RefreshTokens;

namespace TemplateProject.Application.Abstractions.Repository;

public interface IRefreshTokensRepository
{
    Task<RefreshToken?> GetValidTokenWithUserAsync(string refreshTokenHash, CancellationToken cancellationToken = default);
    Task<RefreshToken?> GetValidByHashAsync(string refreshTokenHash, CancellationToken cancellationToken = default);
    Task<RefreshToken?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<List<RefreshToken>> GetRefreshTokensByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<RefreshToken>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<RefreshToken>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);
    void Update(RefreshToken refreshToken);
}
