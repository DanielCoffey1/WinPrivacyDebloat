using CommunityToolkit.Mvvm.ComponentModel;
using WinPrivacyDebloat.Core.Models;

namespace WinPrivacyDebloat.App.ViewModels;

/// <summary>
/// ViewModel wrapper for a Tweak, adding UI state like selection.
/// </summary>
public partial class TweakViewModel : ObservableObject
{
    private readonly Tweak _tweak;

    public TweakViewModel(Tweak tweak)
    {
        _tweak = tweak;
        IsSelected = tweak.DefaultEnabled;
    }

    /// <summary>
    /// The underlying tweak data.
    /// </summary>
    public Tweak Tweak => _tweak;

    /// <summary>
    /// Whether this tweak is selected to be applied.
    /// </summary>
    [ObservableProperty]
    private bool _isSelected;

    /// <summary>
    /// Whether this tweak is supported on the current system.
    /// </summary>
    [ObservableProperty]
    private bool _isSupported = true;

    /// <summary>
    /// Reason if not supported.
    /// </summary>
    [ObservableProperty]
    private string? _notSupportedReason;

    /// <summary>
    /// Current application status (for results display).
    /// </summary>
    [ObservableProperty]
    private TweakResultStatus? _status;

    /// <summary>
    /// Error message if application failed.
    /// </summary>
    [ObservableProperty]
    private string? _errorMessage;

    // Convenience properties for binding
    public string Id => _tweak.Id;
    public string Name => _tweak.Name;
    public string Description => _tweak.Description;
    public TweakCategory Category => _tweak.Category;
    public RiskLevel Risk => _tweak.Risk;
    public bool IsRecommended => _tweak.IsRecommended;
    public bool RequiresReboot => _tweak.RequiresReboot;
    public string? Notes => _tweak.Notes;
    public string? DocumentationUrl => _tweak.DocumentationUrl;

    public string RiskDisplay => Risk switch
    {
        RiskLevel.Low => "Low Risk",
        RiskLevel.Medium => "Medium Risk",
        RiskLevel.High => "High Risk",
        _ => "Unknown"
    };

    public string CategoryDisplay => Category switch
    {
        TweakCategory.Copilot => "Copilot",
        TweakCategory.Telemetry => "Telemetry & Diagnostics",
        TweakCategory.CloudFeatures => "Cloud Features",
        TweakCategory.ConsumerFeatures => "Consumer Features",
        TweakCategory.StartupApps => "Startup Apps",
        TweakCategory.Services => "Services",
        TweakCategory.AppRemoval => "App Removal",
        _ => "Other"
    };

    public string StatusDisplay => Status switch
    {
        TweakResultStatus.Success => "Applied",
        TweakResultStatus.Failed => "Failed",
        TweakResultStatus.Skipped => "Skipped",
        TweakResultStatus.NotSupported => "Not Supported",
        TweakResultStatus.RequiresReboot => "Requires Reboot",
        null => "",
        _ => "Unknown"
    };
}
