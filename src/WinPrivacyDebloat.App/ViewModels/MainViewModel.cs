using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinPrivacyDebloat.Core.Models;
using WinPrivacyDebloat.Core.Services;

namespace WinPrivacyDebloat.App.ViewModels;

/// <summary>
/// Main view model for the application.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly LoggingService _logger;
    private readonly SystemInfoService _systemInfo;
    private readonly BackupService _backupService;
    private readonly RegistryService _registryService;
    private readonly PowerShellService _powerShellService;
    private readonly TweakLoader _tweakLoader;
    private readonly TweakEngine _tweakEngine;

    public MainViewModel()
    {
        // Initialize services
        _logger = new LoggingService();
        _systemInfo = new SystemInfoService(_logger);
        _backupService = new BackupService(_logger);
        _registryService = new RegistryService(_logger);
        _powerShellService = new PowerShellService(_logger);
        _tweakLoader = new TweakLoader(_logger);
        _tweakEngine = new TweakEngine(_logger, _systemInfo, _backupService, _registryService, _powerShellService);

        _tweakEngine.ProgressUpdated += OnProgressUpdated;

        // Load system info
        LoadSystemInfo();

        // Load tweaks
        LoadTweaks();

        // Load backups
        _ = LoadBackupsAsync();
    }

    #region Properties

    [ObservableProperty]
    private SystemInfo? _systemInfo_Display;

    [ObservableProperty]
    private ObservableCollection<TweakViewModel> _allTweaks = new();

    [ObservableProperty]
    private ObservableCollection<TweakViewModel> _filteredTweaks = new();

    [ObservableProperty]
    private ObservableCollection<BackupInfo> _backups = new();

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private TweakCategory? _selectedCategory;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isDryRunMode = true;

    [ObservableProperty]
    private bool _createRestorePoint = true;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private double _progress;

    [ObservableProperty]
    private string _progressText = "";

    [ObservableProperty]
    private bool _showConfirmationPanel;

    [ObservableProperty]
    private bool _showResultsPanel;

    [ObservableProperty]
    private BatchOperationResult? _lastResult;

    public int SelectedCount => AllTweaks.Count(t => t.IsSelected && t.IsSupported);

    public bool CanApply => SelectedCount > 0 && !IsLoading;

    public IEnumerable<TweakCategory> Categories => Enum.GetValues<TweakCategory>();

    #endregion

    #region Commands

    [RelayCommand]
    private void LoadTweaks()
    {
        AllTweaks.Clear();

        var tweaks = _tweakLoader.LoadTweaks();
        var validationResults = _tweakEngine.ValidateTweaks(tweaks);

        foreach (var (tweak, supported, reason) in validationResults)
        {
            var vm = new TweakViewModel(tweak)
            {
                IsSupported = supported,
                NotSupportedReason = reason
            };

            // Subscribe to selection changes
            vm.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(TweakViewModel.IsSelected))
                {
                    OnPropertyChanged(nameof(SelectedCount));
                    OnPropertyChanged(nameof(CanApply));
                }
            };

            AllTweaks.Add(vm);
        }

        ApplyFilter();
        _logger.LogInfo($"Loaded {AllTweaks.Count} tweaks, {AllTweaks.Count(t => t.IsSupported)} supported on this system");
    }

    [RelayCommand]
    private void ApplyFilter()
    {
        FilteredTweaks.Clear();

        var query = SearchText?.ToLowerInvariant() ?? "";

        foreach (var tweak in AllTweaks)
        {
            // Filter by search
            if (!string.IsNullOrEmpty(query))
            {
                if (!tweak.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                    !tweak.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
            }

            // Filter by category
            if (SelectedCategory.HasValue && tweak.Category != SelectedCategory.Value)
            {
                continue;
            }

            FilteredTweaks.Add(tweak);
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnSelectedCategoryChanged(TweakCategory? value) => ApplyFilter();

    [RelayCommand]
    private void SelectRecommended()
    {
        foreach (var tweak in AllTweaks)
        {
            tweak.IsSelected = tweak.IsRecommended && tweak.IsSupported;
        }
    }

    [RelayCommand]
    private void SelectNone()
    {
        foreach (var tweak in AllTweaks)
        {
            tweak.IsSelected = false;
        }
    }

    [RelayCommand]
    private void SelectAll()
    {
        foreach (var tweak in AllTweaks)
        {
            if (tweak.IsSupported && tweak.Risk != RiskLevel.High)
            {
                tweak.IsSelected = true;
            }
        }
    }

    [RelayCommand]
    private void ShowConfirmation()
    {
        if (SelectedCount == 0)
        {
            StatusMessage = "Please select at least one tweak to apply";
            return;
        }

        ShowConfirmationPanel = true;
        ShowResultsPanel = false;
    }

    [RelayCommand]
    private void CancelConfirmation()
    {
        ShowConfirmationPanel = false;
    }

    [RelayCommand]
    private async Task ApplySelectedAsync()
    {
        ShowConfirmationPanel = false;
        IsLoading = true;
        StatusMessage = IsDryRunMode ? "Running dry run..." : "Applying changes...";
        Progress = 0;

        try
        {
            var selectedTweaks = AllTweaks
                .Where(t => t.IsSelected && t.IsSupported)
                .Select(t => t.Tweak)
                .ToList();

            BatchOperationResult result;

            if (IsDryRunMode)
            {
                result = await _tweakEngine.DryRunAsync(selectedTweaks);
                StatusMessage = "Dry run complete. Review the results below.";
            }
            else
            {
                result = await _tweakEngine.ApplyTweaksAsync(selectedTweaks, CreateRestorePoint);
                StatusMessage = $"Applied {result.SuccessCount} tweaks. {result.FailedCount} failed.";
            }

            LastResult = result;

            // Update tweak view models with results
            foreach (var tweakResult in result.Results)
            {
                var vm = AllTweaks.FirstOrDefault(t => t.Id == tweakResult.TweakId);
                if (vm != null)
                {
                    vm.Status = tweakResult.Status;
                    vm.ErrorMessage = tweakResult.ErrorMessage;
                }
            }

            ShowResultsPanel = true;

            // Reload backups list
            await LoadBackupsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError("Error applying tweaks", ex);
            StatusMessage = $"Error: {ex.Message}";
            MessageBox.Show(
                $"An error occurred while applying tweaks:\n\n{ex.Message}",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
            Progress = 100;
        }
    }

    [RelayCommand]
    private async Task RestoreFromBackupAsync(BackupInfo? backup)
    {
        if (backup == null) return;

        var result = MessageBox.Show(
            $"Are you sure you want to restore from backup created on {backup.CreatedAt}?\n\n" +
            $"This will undo {backup.AppliedTweakIds.Count} tweaks.",
            "Confirm Restore",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        IsLoading = true;
        StatusMessage = "Restoring from backup...";

        try
        {
            var success = await _tweakEngine.RestoreFromBackupAsync(backup.BackupId);

            if (success)
            {
                StatusMessage = "Restore completed successfully";
                MessageBox.Show(
                    "Restore completed. Some changes may require a restart to take effect.",
                    "Restore Complete",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            else
            {
                StatusMessage = "Restore completed with some errors";
                MessageBox.Show(
                    "Restore completed with some errors. Please check the log file for details.",
                    "Restore Complete",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            await LoadBackupsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError("Error restoring from backup", ex);
            StatusMessage = $"Restore failed: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void OpenLogFolder()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _logger.LogDirectory,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError("Could not open log folder", ex);
        }
    }

    [RelayCommand]
    private void OpenBackupFolder()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _backupService.BackupDirectory,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError("Could not open backup folder", ex);
        }
    }

    [RelayCommand]
    private void OpenDocumentation(string? url)
    {
        if (string.IsNullOrEmpty(url)) return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError($"Could not open URL: {url}", ex);
        }
    }

    [RelayCommand]
    private void CloseResults()
    {
        ShowResultsPanel = false;

        // Clear statuses
        foreach (var tweak in AllTweaks)
        {
            tweak.Status = null;
            tweak.ErrorMessage = null;
        }
    }

    #endregion

    #region Private Methods

    private void LoadSystemInfo()
    {
        try
        {
            SystemInfo_Display = _systemInfo.GetSystemInfo();

            if (!SystemInfo_Display.IsAdmin)
            {
                StatusMessage = "Warning: Running without administrator privileges";
                _logger.LogWarning("Application is not running with administrator privileges");
            }

            if (!SystemInfo_Display.IsWindows11)
            {
                StatusMessage = "Warning: This tool is designed for Windows 11";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("Error loading system info", ex);
        }
    }

    private async Task LoadBackupsAsync()
    {
        try
        {
            var backupList = await _backupService.GetAllBackupsAsync();
            Backups.Clear();

            foreach (var backup in backupList)
            {
                Backups.Add(backup);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("Error loading backups", ex);
        }
    }

    private void OnProgressUpdated(string message, int current, int total)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            ProgressText = message;
            Progress = total > 0 ? (current * 100.0 / total) : 0;
        });
    }

    #endregion
}
