using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.ValueObjects;

public sealed class DeviceInfo : ValueObject
{
    public string DeviceType { get; private set; } = default!;
    public string OS { get; private set; } = default!;
    public string Browser { get; private set; } = default!;
    public string UserAgent { get; private set; } = default!;

    // Parameterless constructor for EF Core
    private DeviceInfo()
    {
    }

    private DeviceInfo(string deviceType, string os, string browser, string userAgent)
    {
        DeviceType = deviceType;
        OS = os;
        Browser = browser;
        UserAgent = userAgent;
    }

    public static Result<DeviceInfo> Create(string? deviceType, string? os, string? browser, string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(deviceType))
            return Result.Failure<DeviceInfo>(UserErrors.DeviceInfo.DeviceTypeEmpty());

        if (string.IsNullOrWhiteSpace(os))
            return Result.Failure<DeviceInfo>(UserErrors.DeviceInfo.OSEmpty());

        if (string.IsNullOrWhiteSpace(browser))
            return Result.Failure<DeviceInfo>(UserErrors.DeviceInfo.BrowserEmpty());

        if (string.IsNullOrWhiteSpace(userAgent))
            return Result.Failure<DeviceInfo>(UserErrors.DeviceInfo.UserAgentEmpty());

        deviceType = deviceType.Trim();
        os = os.Trim();
        browser = browser.Trim();
        userAgent = userAgent.Trim();

        if (deviceType.Length > 50)
            return Result.Failure<DeviceInfo>(UserErrors.DeviceInfo.DeviceTypeTooLong());

        if (os.Length > 100)
            return Result.Failure<DeviceInfo>(UserErrors.DeviceInfo.OSTooLong());

        if (browser.Length > 100)
            return Result.Failure<DeviceInfo>(UserErrors.DeviceInfo.BrowserTooLong());

        if (userAgent.Length > 500)
            return Result.Failure<DeviceInfo>(UserErrors.DeviceInfo.UserAgentTooLong());

        return Result.Success(new DeviceInfo(deviceType, os, browser, userAgent));
    }

    public static DeviceInfo CreateUnknown() => 
        new("Unknown", "Unknown", "Unknown", "Unknown");

    public bool IsKnownDevice() => 
        DeviceType != "Unknown" && OS != "Unknown" && Browser != "Unknown";

    public string GetDisplayName() => $"{DeviceType} - {OS} ({Browser})";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return DeviceType;
        yield return OS;
        yield return Browser;
        yield return UserAgent;
    }

    public override string ToString() => GetDisplayName();
}
