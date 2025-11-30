namespace TemplateProject.Application.Users.Shared
{
    public sealed record class AuthenticationResponse
    {
        public string AccessToken { get; init; } = default!;
        public string RefreshToken { get; init; } = default!;
        public string TokenType { get; init; } = "Bearer";
        public int ExpiresIn { get; init; }
    }
}
