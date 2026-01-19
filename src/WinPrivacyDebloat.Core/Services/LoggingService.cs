using System.Text;
using WinPrivacyDebloat.Core.Models;

namespace WinPrivacyDebloat.Core.Services;

/// <summary>
/// Provides human-readable logging of all operations.
/// Logs are stored in the user's Documents folder for easy access.
/// </summary>
public class LoggingService : IDisposable
{
    private readonly string _logDirectory;
    private readonly string _currentLogPath;
    private readonly object _lock = new();
    private bool _disposed;

    public LoggingService()
    {
        _logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "WinPrivacyDebloat",
            "Logs");

        Directory.CreateDirectory(_logDirectory);

        var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        _currentLogPath = Path.Combine(_logDirectory, $"session_{timestamp}.log");

        LogInfo("=== WinPrivacyDebloat Session Started ===");
        LogInfo($"Log file: {_currentLogPath}");
    }

    /// <summary>
    /// Gets the path to the current log file.
    /// </summary>
    public string CurrentLogPath => _currentLogPath;

    /// <summary>
    /// Gets the log directory path.
    /// </summary>
    public string LogDirectory => _logDirectory;

    /// <summary>
    /// Logs an informational message.
    /// </summary>
    public void LogInfo(string message)
    {
        WriteLog("INFO", message);
    }

    /// <summary>
    /// Logs a warning message.
    /// </summary>
    public void LogWarning(string message)
    {
        WriteLog("WARN", message);
    }

    /// <summary>
    /// Logs an error message.
    /// </summary>
    public void LogError(string message, Exception? exception = null)
    {
        WriteLog("ERROR", message);
        if (exception != null)
        {
            WriteLog("ERROR", $"Exception: {exception.GetType().Name}: {exception.Message}");
            if (exception.StackTrace != null)
            {
                WriteLog("ERROR", $"Stack trace: {exception.StackTrace}");
            }
        }
    }

    /// <summary>
    /// Logs a tweak application result.
    /// </summary>
    public void LogTweakResult(TweakResult result)
    {
        var operation = result.WasApply ? "APPLY" : "UNDO";
        var dryRun = result.WasDryRun ? " [DRY RUN]" : "";

        WriteLog("TWEAK", $"{operation}{dryRun}: {result.TweakName} ({result.TweakId})");
        WriteLog("TWEAK", $"  Status: {result.Status}");

        if (!string.IsNullOrEmpty(result.ErrorMessage))
        {
            WriteLog("TWEAK", $"  Error: {result.ErrorMessage}");
        }

        foreach (var action in result.ActionResults)
        {
            var status = action.Success ? "OK" : "FAILED";
            WriteLog("TWEAK", $"  [{status}] {action.Description}");

            if (!string.IsNullOrEmpty(action.PreviousValue))
            {
                WriteLog("TWEAK", $"    Previous: {action.PreviousValue}");
            }
            if (!string.IsNullOrEmpty(action.NewValue))
            {
                WriteLog("TWEAK", $"    New: {action.NewValue}");
            }
            if (!string.IsNullOrEmpty(action.ErrorMessage))
            {
                WriteLog("TWEAK", $"    Error: {action.ErrorMessage}");
            }
        }
    }

    /// <summary>
    /// Logs a batch operation summary.
    /// </summary>
    public void LogBatchResult(BatchOperationResult batch)
    {
        var dryRun = batch.WasDryRun ? " [DRY RUN]" : "";
        WriteLog("BATCH", $"=== Batch Operation Complete{dryRun} ===");
        WriteLog("BATCH", $"Operation ID: {batch.OperationId}");
        WriteLog("BATCH", $"Duration: {batch.EndTime - batch.StartTime}");
        WriteLog("BATCH", $"Results: {batch.SuccessCount} success, {batch.FailedCount} failed, {batch.SkippedCount} skipped");

        if (!string.IsNullOrEmpty(batch.BackupPath))
        {
            WriteLog("BATCH", $"Backup: {batch.BackupPath}");
        }
        if (!string.IsNullOrEmpty(batch.RestorePointName))
        {
            WriteLog("BATCH", $"Restore Point: {batch.RestorePointName}");
        }
    }

    /// <summary>
    /// Logs a backup creation event.
    /// </summary>
    public void LogBackup(BackupInfo backup)
    {
        WriteLog("BACKUP", $"Created backup: {backup.BackupId}");
        WriteLog("BACKUP", $"  Path: {backup.BackupPath}");
        WriteLog("BACKUP", $"  Description: {backup.Description}");
        WriteLog("BACKUP", $"  Registry keys backed up: {backup.RegistryBackups.Count}");

        if (!string.IsNullOrEmpty(backup.RestorePointName))
        {
            WriteLog("BACKUP", $"  Restore point: {backup.RestorePointName}");
        }

        foreach (var entry in backup.RegistryBackups)
        {
            WriteLog("BACKUP", $"    - {entry.RegistryPath}");
        }
    }

    /// <summary>
    /// Logs a restore operation.
    /// </summary>
    public void LogRestore(BackupInfo backup)
    {
        WriteLog("RESTORE", $"Restoring from backup: {backup.BackupId}");
        WriteLog("RESTORE", $"  Created: {backup.CreatedAt}");
        WriteLog("RESTORE", $"  Path: {backup.BackupPath}");
    }

    /// <summary>
    /// Gets all log entries from the current session.
    /// </summary>
    public string GetCurrentSessionLog()
    {
        lock (_lock)
        {
            if (File.Exists(_currentLogPath))
            {
                return File.ReadAllText(_currentLogPath);
            }
            return string.Empty;
        }
    }

    /// <summary>
    /// Gets a list of all available log files.
    /// </summary>
    public IEnumerable<string> GetAllLogFiles()
    {
        if (Directory.Exists(_logDirectory))
        {
            return Directory.GetFiles(_logDirectory, "*.log")
                           .OrderByDescending(f => File.GetCreationTime(f));
        }
        return Enumerable.Empty<string>();
    }

    private void WriteLog(string category, string message)
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
        var logLine = $"[{timestamp}] [{category}] {message}";

        lock (_lock)
        {
            try
            {
                File.AppendAllText(_currentLogPath, logLine + Environment.NewLine, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                // If we can't write to log, write to console as fallback
                Console.Error.WriteLine($"Failed to write log: {ex.Message}");
                Console.Error.WriteLine(logLine);
            }
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            LogInfo("=== WinPrivacyDebloat Session Ended ===");
            _disposed = true;
        }
    }
}
