using WinPrivacyDebloat.Core.Models;

namespace WinPrivacyDebloat.Core.Services;

/// <summary>
/// Main engine for applying and reverting tweaks.
/// Orchestrates all services and ensures safety checks are performed.
/// </summary>
public class TweakEngine
{
    private readonly LoggingService _logger;
    private readonly SystemInfoService _systemInfo;
    private readonly BackupService _backupService;
    private readonly RegistryService _registryService;
    private readonly PowerShellService _powerShellService;

    public TweakEngine(
        LoggingService logger,
        SystemInfoService systemInfo,
        BackupService backupService,
        RegistryService registryService,
        PowerShellService powerShellService)
    {
        _logger = logger;
        _systemInfo = systemInfo;
        _backupService = backupService;
        _registryService = registryService;
        _powerShellService = powerShellService;
    }

    /// <summary>
    /// Event raised when progress is updated.
    /// </summary>
    public event Action<string, int, int>? ProgressUpdated;

    /// <summary>
    /// Validates which tweaks are supported on this system.
    /// </summary>
    public List<(Tweak tweak, bool supported, string? reason)> ValidateTweaks(IEnumerable<Tweak> tweaks)
    {
        var results = new List<(Tweak, bool, string?)>();
        var sysInfo = _systemInfo.GetSystemInfo();

        foreach (var tweak in tweaks)
        {
            if (!_systemInfo.IsTweakSupported(tweak))
            {
                var reason = $"Requires build {tweak.MinBuild}-{tweak.MaxBuild}, current is {sysInfo.BuildNumber}";
                results.Add((tweak, false, reason));
            }
            else
            {
                results.Add((tweak, true, null));
            }
        }

        return results;
    }

    /// <summary>
    /// Performs a dry run showing what changes would be made without applying them.
    /// </summary>
    public async Task<BatchOperationResult> DryRunAsync(
        IEnumerable<Tweak> tweaks,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInfo("=== Starting Dry Run ===");
        return await ExecuteTweaksInternalAsync(tweaks, applyMode: true, dryRun: true, cancellationToken);
    }

    /// <summary>
    /// Applies the selected tweaks after creating backups.
    /// </summary>
    public async Task<BatchOperationResult> ApplyTweaksAsync(
        IEnumerable<Tweak> tweaks,
        bool createRestorePoint = true,
        CancellationToken cancellationToken = default)
    {
        var tweakList = tweaks.ToList();
        _logger.LogInfo($"=== Applying {tweakList.Count} Tweaks ===");

        var result = new BatchOperationResult
        {
            StartTime = DateTime.Now
        };

        try
        {
            // Create backup before making any changes
            _logger.LogInfo("Creating backup before applying changes...");
            ProgressUpdated?.Invoke("Creating backup...", 0, tweakList.Count + 1);

            var backup = await _backupService.CreateBackupAsync(
                tweakList,
                createRestorePoint,
                cancellationToken);

            result.BackupPath = backup.BackupPath;
            result.RestorePointName = backup.RestorePointName;

            // Apply tweaks
            var batchResult = await ExecuteTweaksInternalAsync(
                tweakList,
                applyMode: true,
                dryRun: false,
                cancellationToken);

            result.Results = batchResult.Results;
            result.EndTime = DateTime.Now;

            _logger.LogBatchResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError("Batch operation failed", ex);
            result.EndTime = DateTime.Now;
        }

        return result;
    }

    /// <summary>
    /// Reverts the selected tweaks using their undo actions.
    /// </summary>
    public async Task<BatchOperationResult> UndoTweaksAsync(
        IEnumerable<Tweak> tweaks,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInfo("=== Undoing Tweaks ===");
        return await ExecuteTweaksInternalAsync(tweaks, applyMode: false, dryRun: false, cancellationToken);
    }

    /// <summary>
    /// Restores from a specific backup.
    /// </summary>
    public async Task<bool> RestoreFromBackupAsync(
        Guid backupId,
        CancellationToken cancellationToken = default)
    {
        var backups = await _backupService.GetAllBackupsAsync(cancellationToken);
        var backup = backups.FirstOrDefault(b => b.BackupId == backupId);

        if (backup == null)
        {
            _logger.LogError($"Backup not found: {backupId}");
            return false;
        }

        return await _backupService.RestoreFromBackupAsync(backup, cancellationToken);
    }

    /// <summary>
    /// Executes a single tweak action.
    /// </summary>
    private async Task<ActionResult> ExecuteActionAsync(
        TweakAction action,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        return action.Type switch
        {
            TweakActionType.Registry => ExecuteRegistryAction(action, dryRun),
            TweakActionType.PowerShell => await ExecutePowerShellActionAsync(action, dryRun, cancellationToken),
            TweakActionType.Service => await ExecuteServiceActionAsync(action, dryRun, cancellationToken),
            TweakActionType.AppRemoval => await ExecuteAppRemovalActionAsync(action, dryRun, cancellationToken),
            _ => new ActionResult
            {
                Description = action.ActionDescription ?? "Unknown action",
                Success = false,
                ErrorMessage = $"Unknown action type: {action.Type}"
            }
        };
    }

    private ActionResult ExecuteRegistryAction(TweakAction action, bool dryRun)
    {
        if (action.Delete)
        {
            return _registryService.DeleteValue(action.Target, action.ValueName ?? "", dryRun);
        }

        if (string.IsNullOrEmpty(action.Value))
        {
            return new ActionResult
            {
                Description = action.ActionDescription ?? $"Set {action.Target}",
                Success = false,
                ErrorMessage = "No value specified for registry action"
            };
        }

        return _registryService.SetValue(
            action.Target,
            action.ValueName ?? "",
            action.Value,
            action.ValueType,
            dryRun);
    }

    private async Task<ActionResult> ExecutePowerShellActionAsync(
        TweakAction action,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(action.Script))
        {
            return new ActionResult
            {
                Description = action.ActionDescription ?? "PowerShell action",
                Success = false,
                ErrorMessage = "No script specified"
            };
        }

        return await _powerShellService.ExecuteScriptAsync(
            action.Script,
            action.ActionDescription ?? "Execute PowerShell script",
            dryRun,
            cancellationToken);
    }

    private async Task<ActionResult> ExecuteServiceActionAsync(
        TweakAction action,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(action.Value))
        {
            return new ActionResult
            {
                Description = action.ActionDescription ?? $"Configure service {action.Target}",
                Success = false,
                ErrorMessage = "No startup type specified"
            };
        }

        var startupType = action.Value.ToLowerInvariant() switch
        {
            "automatic" => ServiceStartupType.Automatic,
            "manual" => ServiceStartupType.Manual,
            "disabled" => ServiceStartupType.Disabled,
            _ => throw new ArgumentException($"Invalid startup type: {action.Value}")
        };

        return await _powerShellService.SetServiceStartupTypeAsync(
            action.Target,
            startupType,
            dryRun,
            cancellationToken);
    }

    private async Task<ActionResult> ExecuteAppRemovalActionAsync(
        TweakAction action,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        return await _powerShellService.RemoveAppxPackageAsync(
            action.Target,
            action.ActionDescription ?? action.Target,
            dryRun,
            cancellationToken);
    }

    private async Task<BatchOperationResult> ExecuteTweaksInternalAsync(
        IEnumerable<Tweak> tweaks,
        bool applyMode,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        var tweakList = tweaks.ToList();
        var result = new BatchOperationResult
        {
            StartTime = DateTime.Now,
            WasDryRun = dryRun
        };

        var current = 0;
        foreach (var tweak in tweakList)
        {
            cancellationToken.ThrowIfCancellationRequested();

            current++;
            var operation = applyMode ? "Applying" : "Reverting";
            ProgressUpdated?.Invoke($"{operation}: {tweak.Name}", current, tweakList.Count);

            var tweakResult = new TweakResult
            {
                TweakId = tweak.Id,
                TweakName = tweak.Name,
                WasApply = applyMode,
                WasDryRun = dryRun
            };

            // Check if tweak is supported
            if (!_systemInfo.IsTweakSupported(tweak))
            {
                tweakResult.Status = TweakResultStatus.NotSupported;
                tweakResult.ErrorMessage = "Tweak not supported on this Windows version";
                result.Results.Add(tweakResult);
                _logger.LogTweakResult(tweakResult);
                continue;
            }

            // Get the appropriate actions
            var actions = applyMode ? tweak.ApplyActions : tweak.UndoActions;

            try
            {
                var allSuccess = true;
                foreach (var action in actions)
                {
                    var actionResult = await ExecuteActionAsync(action, dryRun, cancellationToken);
                    tweakResult.ActionResults.Add(actionResult);

                    if (!actionResult.Success)
                    {
                        allSuccess = false;
                    }
                }

                tweakResult.Status = allSuccess
                    ? (tweak.RequiresReboot ? TweakResultStatus.RequiresReboot : TweakResultStatus.Success)
                    : TweakResultStatus.Failed;

                if (!allSuccess)
                {
                    tweakResult.ErrorMessage = "One or more actions failed";
                }
            }
            catch (Exception ex)
            {
                tweakResult.Status = TweakResultStatus.Failed;
                tweakResult.ErrorMessage = ex.Message;
                _logger.LogError($"Error executing tweak {tweak.Id}", ex);
            }

            result.Results.Add(tweakResult);
            _logger.LogTweakResult(tweakResult);
        }

        result.EndTime = DateTime.Now;
        return result;
    }
}
