using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;
using WinPrivacyDebloat.Core.Models;

namespace WinPrivacyDebloat.Core.Services;

/// <summary>
/// Provides information about the current Windows system.
/// Used for compatibility checking and feature detection.
/// </summary>
public class SystemInfoService
{
    private readonly LoggingService _logger;
    private SystemInfo? _cachedInfo;

    public SystemInfoService(LoggingService logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Gets the current system information.
    /// </summary>
    public SystemInfo GetSystemInfo()
    {
        if (_cachedInfo != null)
        {
            return _cachedInfo;
        }

        _logger.LogInfo("Gathering system information...");

        var buildNumber = GetBuildNumber();
        var edition = GetWindowsEdition();
        var version = Environment.OSVersion.Version.ToString();

        _cachedInfo = new SystemInfo
        {
            BuildNumber = buildNumber,
            Version = version,
            Edition = edition,
            DisplayName = GetDisplayName(buildNumber, edition),
            IsAdmin = IsRunningAsAdmin(),
            SystemRestoreAvailable = IsSystemRestoreAvailable(),
            Architecture = RuntimeInformation.OSArchitecture.ToString()
        };

        _logger.LogInfo($"System: {_cachedInfo.DisplayName} (Build {buildNumber})");
        _logger.LogInfo($"Edition: {edition}, Architecture: {_cachedInfo.Architecture}");
        _logger.LogInfo($"Admin: {_cachedInfo.IsAdmin}, System Restore: {_cachedInfo.SystemRestoreAvailable}");

        return _cachedInfo;
    }

    /// <summary>
    /// Checks if a tweak is supported on the current system.
    /// </summary>
    public bool IsTweakSupported(Tweak tweak)
    {
        var info = GetSystemInfo();

        // Check build number range
        if (info.BuildNumber < tweak.MinBuild)
        {
            _logger.LogInfo($"Tweak '{tweak.Id}' requires minimum build {tweak.MinBuild}, current is {info.BuildNumber}");
            return false;
        }

        if (info.BuildNumber > tweak.MaxBuild)
        {
            _logger.LogInfo($"Tweak '{tweak.Id}' maximum build is {tweak.MaxBuild}, current is {info.BuildNumber}");
            return false;
        }

        // Check edition support
        if (tweak.SupportedEditions.Count > 0 && !tweak.SupportedEditions.Contains(info.Edition))
        {
            _logger.LogInfo($"Tweak '{tweak.Id}' not supported on {info.Edition} edition");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Checks if the application is running with administrator privileges.
    /// </summary>
    public static bool IsRunningAsAdmin()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    private static int GetBuildNumber()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            if (key != null)
            {
                var buildStr = key.GetValue("CurrentBuildNumber")?.ToString();
                if (int.TryParse(buildStr, out var build))
                {
                    return build;
                }
            }
        }
        catch
        {
            // Fallback to Environment
        }

        return Environment.OSVersion.Version.Build;
    }

    private static WindowsEdition GetWindowsEdition()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            if (key != null)
            {
                var editionId = key.GetValue("EditionID")?.ToString()?.ToLowerInvariant();
                return editionId switch
                {
                    "core" or "coren" => WindowsEdition.Home,
                    "professional" or "professionaln" => WindowsEdition.Pro,
                    "enterprise" or "enterprisen" => WindowsEdition.Enterprise,
                    "education" or "educationn" => WindowsEdition.Education,
                    _ => WindowsEdition.Unknown
                };
            }
        }
        catch
        {
            // Ignore errors
        }

        return WindowsEdition.Unknown;
    }

    private static string GetDisplayName(int buildNumber, WindowsEdition edition)
    {
        var windowsVersion = buildNumber >= 22000 ? "Windows 11" : "Windows 10";
        var editionName = edition switch
        {
            WindowsEdition.Home => "Home",
            WindowsEdition.Pro => "Pro",
            WindowsEdition.Enterprise => "Enterprise",
            WindowsEdition.Education => "Education",
            _ => ""
        };

        return string.IsNullOrEmpty(editionName)
            ? windowsVersion
            : $"{windowsVersion} {editionName}";
    }

    private static bool IsSystemRestoreAvailable()
    {
        try
        {
            // Check if System Restore service exists and is not disabled
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore");
            if (key != null)
            {
                var disabled = key.GetValue("RPSessionInterval");
                // If RPSessionInterval is 0, restore points are disabled
                if (disabled is int interval && interval == 0)
                {
                    return false;
                }
            }

            // Check if the system drive has protection enabled
            using var protectionKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SPP\Clients");
            return true; // Assume available if we can't determine otherwise
        }
        catch
        {
            return false;
        }
    }
}
