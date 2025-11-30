namespace TemplateProject.Application.Users.ManageTwoFactor;

public sealed record class GenerateTwoFactorQrCodeResponse(string SecretKey, string QrCodeUri);
