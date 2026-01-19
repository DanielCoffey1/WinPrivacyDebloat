namespace WinPrivacyDebloat.Core.Models;

/// <summary>
/// Result of applying or reverting a single tweak.
/// </summary>
public class TweakResult
{
    /// <summary>
    /// The tweak that was executed.
    /// </summary>
    public required string TweakId { get; set; }

    /// <summary>
    /// The name of the tweak.
    /// </summary>
    public required string TweakName { get; set; }

    /// <summary>
    /// Whether the operation was Apply or Undo.
    /// </summary>
    public bool WasApply { get; set; }

    /// <summary>
    /// The overall status of the operation.
    /// </summary>
    public TweakResultStatus Status { get; set; }

    /// <summary>
    /// Error message if the operation failed.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Detailed results for each action within the tweak.
    /// </summary>
    public List<ActionResult> ActionResults { get; set; } = new();

    /// <summary>
    /// Timestamp when the operation completed.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;

    /// <summary>
    /// Whether this was a dry run (no changes made).
    /// </summary>
    public bool WasDryRun { get; set; }
}

/// <summary>
/// Result of a single action within a tweak.
/// </summary>
public class ActionResult
{
    /// <summary>
    /// Description of the action.
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Whether this action succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// The previous value before the change (for logging/undo).
    /// </summary>
    public string? PreviousValue { get; set; }

    /// <summary>
    /// The new value after the change.
    /// </summary>
    public string? NewValue { get; set; }

    /// <summary>
    /// Error message if this action failed.
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Summary of a batch operation (multiple tweaks applied at once).
/// </summary>
public class BatchOperationResult
{
    /// <summary>
    /// Unique identifier for this batch operation.
    /// </summary>
    public Guid OperationId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// When the operation started.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// When the operation completed.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Whether this was a dry run.
    /// </summary>
    public bool WasDryRun { get; set; }

    /// <summary>
    /// Results for each tweak in the batch.
    /// </summary>
    public List<TweakResult> Results { get; set; } = new();

    /// <summary>
    /// Path to the backup created before this operation.
    /// </summary>
    public string? BackupPath { get; set; }

    /// <summary>
    /// System restore point name if created.
    /// </summary>
    public string? RestorePointName { get; set; }

    /// <summary>
    /// Number of successful tweaks.
    /// </summary>
    public int SuccessCount => Results.Count(r => r.Status == TweakResultStatus.Success);

    /// <summary>
    /// Number of failed tweaks.
    /// </summary>
    public int FailedCount => Results.Count(r => r.Status == TweakResultStatus.Failed);

    /// <summary>
    /// Number of skipped tweaks.
    /// </summary>
    public int SkippedCount => Results.Count(r => r.Status == TweakResultStatus.Skipped ||
                                                    r.Status == TweakResultStatus.NotSupported);
}
