namespace WinPrivacyDebloat.Core.Models;

/// <summary>
/// Risk level classification for tweaks.
/// Higher risk tweaks are defaulted to OFF and require explicit user consent.
/// </summary>
public enum RiskLevel
{
    /// <summary>
    /// Safe preference changes with no functional impact.
    /// Example: Disabling tips and suggestions.
    /// </summary>
    Low = 0,

    /// <summary>
    /// May affect some non-essential features.
    /// Example: Disabling telemetry to minimum level.
    /// </summary>
    Medium = 1,

    /// <summary>
    /// Significant behavior changes. Default OFF.
    /// Example: Removing preinstalled apps.
    /// </summary>
    High = 2
}

/// <summary>
/// Categories for organizing tweaks in the UI.
/// </summary>
public enum TweakCategory
{
    Copilot,
    Telemetry,
    CloudFeatures,
    ConsumerFeatures,
    StartupApps,
    Services,
    AppRemoval
}

/// <summary>
/// The type of action a tweak performs.
/// </summary>
public enum TweakActionType
{
    /// <summary>
    /// Modifies a registry value.
    /// </summary>
    Registry,

    /// <summary>
    /// Executes a PowerShell command.
    /// </summary>
    PowerShell,

    /// <summary>
    /// Manages a Windows service.
    /// </summary>
    Service,

    /// <summary>
    /// Removes a UWP/Store application.
    /// </summary>
    AppRemoval,

    /// <summary>
    /// Manages startup entries.
    /// </summary>
    Startup
}

/// <summary>
/// Result status of a tweak execution.
/// </summary>
public enum TweakResultStatus
{
    Success,
    Failed,
    Skipped,
    NotSupported,
    RequiresReboot
}

/// <summary>
/// Windows edition types.
/// </summary>
public enum WindowsEdition
{
    Unknown,
    Home,
    Pro,
    Enterprise,
    Education
}
