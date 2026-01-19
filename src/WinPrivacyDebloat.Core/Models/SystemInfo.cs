namespace WinPrivacyDebloat.Core.Models;

/// <summary>
/// Information about the current Windows system.
/// </summary>
public class SystemInfo
{
    /// <summary>
    /// Windows build number (e.g., 22621 for Windows 11 22H2).
    /// </summary>
    public int BuildNumber { get; set; }

    /// <summary>
    /// Windows version string (e.g., "10.0.22621").
    /// </summary>
    public required string Version { get; set; }

    /// <summary>
    /// Windows edition (Home, Pro, Enterprise, Education).
    /// </summary>
    public WindowsEdition Edition { get; set; }

    /// <summary>
    /// Display name (e.g., "Windows 11 Pro").
    /// </summary>
    public required string DisplayName { get; set; }

    /// <summary>
    /// Whether the current user has administrator privileges.
    /// </summary>
    public bool IsAdmin { get; set; }

    /// <summary>
    /// Whether System Restore is available.
    /// </summary>
    public bool SystemRestoreAvailable { get; set; }

    /// <summary>
    /// Whether this is Windows 11 (build >= 22000).
    /// </summary>
    public bool IsWindows11 => BuildNumber >= 22000;

    /// <summary>
    /// Architecture (x64, ARM64).
    /// </summary>
    public required string Architecture { get; set; }
}

/// <summary>
/// Information about an installed UWP/Store application.
/// </summary>
public class InstalledApp
{
    /// <summary>
    /// The package full name.
    /// </summary>
    public required string PackageFullName { get; set; }

    /// <summary>
    /// The package family name.
    /// </summary>
    public required string PackageFamilyName { get; set; }

    /// <summary>
    /// Display name of the app.
    /// </summary>
    public required string DisplayName { get; set; }

    /// <summary>
    /// Publisher of the app.
    /// </summary>
    public string? Publisher { get; set; }

    /// <summary>
    /// Version of the installed app.
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// Whether this is a framework package (should not be removed).
    /// </summary>
    public bool IsFramework { get; set; }

    /// <summary>
    /// Whether this app is considered safe to remove.
    /// </summary>
    public bool IsSafeToRemove { get; set; }

    /// <summary>
    /// Category for UI display.
    /// </summary>
    public string? Category { get; set; }
}

/// <summary>
/// Information about a Windows service.
/// </summary>
public class ServiceInfo
{
    /// <summary>
    /// The service name (used in sc.exe and registry).
    /// </summary>
    public required string ServiceName { get; set; }

    /// <summary>
    /// Display name of the service.
    /// </summary>
    public required string DisplayName { get; set; }

    /// <summary>
    /// Description of the service.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Current startup type.
    /// </summary>
    public ServiceStartupType StartupType { get; set; }

    /// <summary>
    /// Current status (Running, Stopped, etc.).
    /// </summary>
    public required string Status { get; set; }

    /// <summary>
    /// Whether this service is safe to disable.
    /// </summary>
    public bool IsSafeToDisable { get; set; }

    /// <summary>
    /// Why this service should/shouldn't be disabled.
    /// </summary>
    public string? SafetyNotes { get; set; }
}

/// <summary>
/// Service startup types.
/// </summary>
public enum ServiceStartupType
{
    Automatic,
    AutomaticDelayedStart,
    Manual,
    Disabled
}

/// <summary>
/// Information about a startup program.
/// </summary>
public class StartupEntry
{
    /// <summary>
    /// Name of the startup entry.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Command/path that is executed.
    /// </summary>
    public required string Command { get; set; }

    /// <summary>
    /// Location (Registry Run key, Startup folder, Task Scheduler).
    /// </summary>
    public required string Location { get; set; }

    /// <summary>
    /// Whether this entry is currently enabled.
    /// </summary>
    public bool IsEnabled { get; set; }

    /// <summary>
    /// Publisher/company if known.
    /// </summary>
    public string? Publisher { get; set; }

    /// <summary>
    /// Whether this is safe to disable.
    /// </summary>
    public bool IsSafeToDisable { get; set; }
}
