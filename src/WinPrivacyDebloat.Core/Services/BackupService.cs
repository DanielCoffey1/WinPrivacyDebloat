using System.Diagnostics;
using System.Text.Json;
using Microsoft.Win32;
using WinPrivacyDebloat.Core.Models;

namespace WinPrivacyDebloat.Core.Services;

/// <summary>
/// Handles backup and restore operations for registry keys and system state.
/// Creates System Restore Points when available and exports registry keys before modification.
/// </summary>
public class BackupService
{
    private readonly LoggingService _logger;
    private readonly string _backupDirectory;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public BackupService(LoggingService logger)
    {
        _logger = logger;
        _backupDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "WinPrivacyDebloat",
            "Backups");

        Directory.CreateDirectory(_backupDirectory);
    }

    /// <summary>
    /// Gets the backup directory path.
    /// </summary>
    public string BackupDirectory => _backupDirectory;

    /// <summary>
    /// Creates a full backup before applying tweaks.
    /// </summary>
    public async Task<BackupInfo> CreateBackupAsync(
        IEnumerable<Tweak> tweaksToApply,
        bool createRestorePoint,
        CancellationToken cancellationToken = default)
    {
        var tweakList = tweaksToApply.ToList();
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        var backupPath = Path.Combine(_backupDirectory, $"backup_{timestamp}");

        Directory.CreateDirectory(backupPath);

        var backup = new BackupInfo
        {
            Description = $"Backup before applying {tweakList.Count} tweaks",
            BackupPath = backupPath,
            AppliedTweakIds = tweakList.Select(t => t.Id).ToList(),
            WindowsBuild = Environment.OSVersion.Version.Build
        };

        _logger.LogInfo($"Creating backup at: {backupPath}");

        // Create System Restore Point if requested and available
        if (createRestorePoint)
        {
            var restorePointName = await CreateRestorePointAsync(
                $"WinPrivacyDebloat - {timestamp}",
                cancellationToken);

            backup.RestorePointName = restorePointName;
        }

        // Collect all unique registry paths from the tweaks
        var registryPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tweak in tweakList)
        {
            foreach (var action in tweak.ApplyActions.Where(a => a.Type == TweakActionType.Registry))
            {
                registryPaths.Add(action.Target);
            }
        }

        // Export each registry path
        foreach (var regPath in registryPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entry = await ExportRegistryKeyAsync(regPath, backupPath, cancellationToken);
            if (entry != null)
            {
                backup.RegistryBackups.Add(entry);
            }
        }

        // Save backup metadata
        var metadataPath = Path.Combine(backupPath, "backup_info.json");
        var json = JsonSerializer.Serialize(backup, JsonOptions);
        await File.WriteAllTextAsync(metadataPath, json, cancellationToken);

        // Generate and save undo plan
        var undoPlan = GenerateUndoPlan(backup, tweakList);
        var undoPlanPath = Path.Combine(backupPath, "undo_plan.json");
        var undoJson = JsonSerializer.Serialize(undoPlan, JsonOptions);
        await File.WriteAllTextAsync(undoPlanPath, undoJson, cancellationToken);

        _logger.LogBackup(backup);

        return backup;
    }

    /// <summary>
    /// Restores the system to a previous backup state.
    /// </summary>
    public async Task<bool> RestoreFromBackupAsync(
        BackupInfo backup,
        CancellationToken cancellationToken = default)
    {
        _logger.LogRestore(backup);

        var success = true;

        // Import each registry backup file
        foreach (var entry in backup.RegistryBackups)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (File.Exists(entry.BackupFilePath))
            {
                try
                {
                    await ImportRegistryFileAsync(entry.BackupFilePath, cancellationToken);
                    _logger.LogInfo($"Restored registry: {entry.RegistryPath}");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Failed to restore {entry.RegistryPath}", ex);
                    success = false;
                }
            }
            else if (!entry.KeyExisted)
            {
                // Key didn't exist before, so we should delete it
                try
                {
                    DeleteRegistryKey(entry.RegistryPath);
                    _logger.LogInfo($"Deleted newly created key: {entry.RegistryPath}");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Could not delete key {entry.RegistryPath}: {ex.Message}");
                }
            }
        }

        // Mark backup as restored
        backup.HasBeenRestored = true;
        var metadataPath = Path.Combine(backup.BackupPath, "backup_info.json");
        var json = JsonSerializer.Serialize(backup, JsonOptions);
        await File.WriteAllTextAsync(metadataPath, json, cancellationToken);

        return success;
    }

    /// <summary>
    /// Gets all available backups.
    /// </summary>
    public async Task<IEnumerable<BackupInfo>> GetAllBackupsAsync(CancellationToken cancellationToken = default)
    {
        var backups = new List<BackupInfo>();

        if (!Directory.Exists(_backupDirectory))
        {
            return backups;
        }

        foreach (var dir in Directory.GetDirectories(_backupDirectory, "backup_*"))
        {
            var metadataPath = Path.Combine(dir, "backup_info.json");
            if (File.Exists(metadataPath))
            {
                try
                {
                    var json = await File.ReadAllTextAsync(metadataPath, cancellationToken);
                    var backup = JsonSerializer.Deserialize<BackupInfo>(json);
                    if (backup != null)
                    {
                        backups.Add(backup);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Could not read backup metadata from {dir}: {ex.Message}");
                }
            }
        }

        return backups.OrderByDescending(b => b.CreatedAt);
    }

    /// <summary>
    /// Gets the undo plan for a specific backup.
    /// </summary>
    public async Task<UndoPlan?> GetUndoPlanAsync(Guid backupId, CancellationToken cancellationToken = default)
    {
        var backups = await GetAllBackupsAsync(cancellationToken);
        var backup = backups.FirstOrDefault(b => b.BackupId == backupId);

        if (backup == null)
        {
            return null;
        }

        var undoPlanPath = Path.Combine(backup.BackupPath, "undo_plan.json");
        if (File.Exists(undoPlanPath))
        {
            var json = await File.ReadAllTextAsync(undoPlanPath, cancellationToken);
            return JsonSerializer.Deserialize<UndoPlan>(json);
        }

        return null;
    }

    /// <summary>
    /// Exports a single registry key for backup before modification.
    /// </summary>
    public async Task<RegistryBackupEntry?> ExportRegistryKeyAsync(
        string registryPath,
        string backupPath,
        CancellationToken cancellationToken = default)
    {
        // Convert registry path to file-safe name
        var safeName = registryPath
            .Replace("\\", "_")
            .Replace(":", "_")
            .Replace("/", "_");
        var exportPath = Path.Combine(backupPath, $"{safeName}.reg");

        // Check if key exists
        var (hive, subKey) = ParseRegistryPath(registryPath);
        bool keyExists;

        try
        {
            using var key = hive.OpenSubKey(subKey);
            keyExists = key != null;
        }
        catch
        {
            keyExists = false;
        }

        if (!keyExists)
        {
            _logger.LogInfo($"Registry key does not exist (will be created): {registryPath}");
            return new RegistryBackupEntry
            {
                RegistryPath = registryPath,
                BackupFilePath = exportPath,
                KeyExisted = false
            };
        }

        // Export using reg.exe (most reliable method)
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "reg.exe",
                Arguments = $"export \"{registryPath}\" \"{exportPath}\" /y",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = Process.Start(psi);
            if (process != null)
            {
                await process.WaitForExitAsync(cancellationToken);

                if (process.ExitCode == 0 && File.Exists(exportPath))
                {
                    _logger.LogInfo($"Exported registry: {registryPath}");
                    return new RegistryBackupEntry
                    {
                        RegistryPath = registryPath,
                        BackupFilePath = exportPath,
                        KeyExisted = true
                    };
                }
                else
                {
                    var error = await process.StandardError.ReadToEndAsync(cancellationToken);
                    _logger.LogWarning($"Failed to export {registryPath}: {error}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error exporting registry {registryPath}", ex);
        }

        return null;
    }

    private async Task<string?> CreateRestorePointAsync(string description, CancellationToken cancellationToken)
    {
        _logger.LogInfo($"Creating System Restore Point: {description}");

        try
        {
            // Use WMI to create a restore point
            // Note: This requires admin privileges and System Restore to be enabled
            var script = $@"
$description = '{description.Replace("'", "''")}'
Checkpoint-Computer -Description $description -RestorePointType 'MODIFY_SETTINGS'
";
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{script}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = Process.Start(psi);
            if (process != null)
            {
                await process.WaitForExitAsync(cancellationToken);

                if (process.ExitCode == 0)
                {
                    _logger.LogInfo($"System Restore Point created: {description}");
                    return description;
                }
                else
                {
                    var error = await process.StandardError.ReadToEndAsync(cancellationToken);
                    _logger.LogWarning($"Could not create restore point: {error}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"System Restore Point creation failed: {ex.Message}");
        }

        return null;
    }

    private async Task ImportRegistryFileAsync(string regFilePath, CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "reg.exe",
            Arguments = $"import \"{regFilePath}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(psi);
        if (process != null)
        {
            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode != 0)
            {
                var error = await process.StandardError.ReadToEndAsync(cancellationToken);
                throw new Exception($"Registry import failed: {error}");
            }
        }
    }

    private static void DeleteRegistryKey(string registryPath)
    {
        var (hive, subKey) = ParseRegistryPath(registryPath);

        // Get parent key and name
        var lastSlash = subKey.LastIndexOf('\\');
        if (lastSlash > 0)
        {
            var parentPath = subKey.Substring(0, lastSlash);
            var keyName = subKey.Substring(lastSlash + 1);

            using var parentKey = hive.OpenSubKey(parentPath, writable: true);
            parentKey?.DeleteSubKeyTree(keyName, throwOnMissingSubKey: false);
        }
    }

    private static (RegistryKey hive, string subKey) ParseRegistryPath(string path)
    {
        var parts = path.Split('\\', 2);
        var hiveName = parts[0].ToUpperInvariant();
        var subKey = parts.Length > 1 ? parts[1] : "";

        var hive = hiveName switch
        {
            "HKEY_LOCAL_MACHINE" or "HKLM" => Registry.LocalMachine,
            "HKEY_CURRENT_USER" or "HKCU" => Registry.CurrentUser,
            "HKEY_CLASSES_ROOT" or "HKCR" => Registry.ClassesRoot,
            "HKEY_USERS" or "HKU" => Registry.Users,
            "HKEY_CURRENT_CONFIG" => Registry.CurrentConfig,
            _ => throw new ArgumentException($"Unknown registry hive: {hiveName}")
        };

        return (hive, subKey);
    }

    private UndoPlan GenerateUndoPlan(BackupInfo backup, List<Tweak> tweaks)
    {
        var plan = new UndoPlan
        {
            BackupId = backup.BackupId,
            CreatedAt = backup.CreatedAt,
            Description = $"Undo plan for {tweaks.Count} tweaks applied at {backup.CreatedAt}"
        };

        var order = 0;
        foreach (var tweak in tweaks)
        {
            // Add registry restore steps
            foreach (var action in tweak.ApplyActions.Where(a => a.Type == TweakActionType.Registry))
            {
                var regBackup = backup.RegistryBackups.FirstOrDefault(
                    r => r.RegistryPath.Equals(action.Target, StringComparison.OrdinalIgnoreCase));

                if (regBackup != null)
                {
                    plan.Steps.Add(new UndoStep
                    {
                        Order = order++,
                        TweakId = tweak.Id,
                        Description = $"Restore registry: {action.Target}",
                        ActionType = TweakActionType.Registry,
                        UndoData = regBackup.BackupFilePath
                    });
                }
            }

            // Add explicit undo actions from tweak definition
            foreach (var undoAction in tweak.UndoActions)
            {
                plan.Steps.Add(new UndoStep
                {
                    Order = order++,
                    TweakId = tweak.Id,
                    Description = undoAction.ActionDescription ?? $"Undo: {tweak.Name}",
                    ActionType = undoAction.Type,
                    UndoData = undoAction.Script ?? undoAction.Value ?? ""
                });
            }
        }

        return plan;
    }
}
