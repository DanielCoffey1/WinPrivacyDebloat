using System.Text.Json.Serialization;

namespace WinPrivacyDebloat.Core.Models;

/// <summary>
/// Represents a single privacy/debloat tweak that can be applied or reverted.
/// All tweaks are data-driven and loaded from the tweaks.json rules file.
/// </summary>
public class Tweak
{
    /// <summary>
    /// Unique identifier for this tweak.
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// Human-readable name displayed in the UI.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Detailed description of what this tweak does.
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Category for UI organization.
    /// </summary>
    public TweakCategory Category { get; set; }

    /// <summary>
    /// Risk level determines default state and warnings.
    /// </summary>
    public RiskLevel Risk { get; set; }

    /// <summary>
    /// Whether this tweak is part of the "Recommended" preset.
    /// </summary>
    public bool IsRecommended { get; set; }

    /// <summary>
    /// Whether this tweak is enabled by default.
    /// High-risk tweaks should always default to false.
    /// </summary>
    public bool DefaultEnabled { get; set; }

    /// <summary>
    /// Minimum Windows build number required for this tweak.
    /// Use 0 for no minimum.
    /// </summary>
    public int MinBuild { get; set; }

    /// <summary>
    /// Maximum Windows build number supported.
    /// Use int.MaxValue for no maximum.
    /// </summary>
    public int MaxBuild { get; set; } = int.MaxValue;

    /// <summary>
    /// Windows editions where this tweak is supported.
    /// Empty means all editions.
    /// </summary>
    public List<WindowsEdition> SupportedEditions { get; set; } = new();

    /// <summary>
    /// The actions to perform when applying this tweak.
    /// </summary>
    public List<TweakAction> ApplyActions { get; set; } = new();

    /// <summary>
    /// The actions to perform when reverting this tweak.
    /// </summary>
    public List<TweakAction> UndoActions { get; set; } = new();

    /// <summary>
    /// Additional notes or warnings to display.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Microsoft documentation URL for reference.
    /// </summary>
    public string? DocumentationUrl { get; set; }

    /// <summary>
    /// Whether this tweak requires a system reboot to take effect.
    /// </summary>
    public bool RequiresReboot { get; set; }
}

/// <summary>
/// Represents a single action within a tweak (e.g., set one registry value).
/// </summary>
public class TweakAction
{
    /// <summary>
    /// The type of action to perform.
    /// </summary>
    public TweakActionType Type { get; set; }

    /// <summary>
    /// For Registry: The full registry path (e.g., HKLM\SOFTWARE\...).
    /// For Service: The service name.
    /// For AppRemoval: The package family name.
    /// </summary>
    public required string Target { get; set; }

    /// <summary>
    /// For Registry: The value name to set.
    /// </summary>
    public string? ValueName { get; set; }

    /// <summary>
    /// For Registry: The value to set (as string, will be converted based on ValueType).
    /// For Service: The startup type (Disabled, Manual, Automatic).
    /// </summary>
    public string? Value { get; set; }

    /// <summary>
    /// For Registry: The registry value type (DWORD, String, etc.).
    /// </summary>
    public RegistryValueType ValueType { get; set; } = RegistryValueType.DWord;

    /// <summary>
    /// For PowerShell: The script to execute.
    /// </summary>
    public string? Script { get; set; }

    /// <summary>
    /// Description of what this specific action does.
    /// </summary>
    public string? ActionDescription { get; set; }

    /// <summary>
    /// Whether to delete the value/key instead of setting it.
    /// </summary>
    public bool Delete { get; set; }
}

/// <summary>
/// Registry value types for type-safe registry operations.
/// </summary>
public enum RegistryValueType
{
    DWord,
    QWord,
    String,
    ExpandString,
    MultiString,
    Binary
}
