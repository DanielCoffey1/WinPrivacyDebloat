namespace WinPrivacyDebloat.Core.Models;

/// <summary>
/// Information about a backup created before applying tweaks.
/// </summary>
public class BackupInfo
{
    /// <summary>
    /// Unique identifier for this backup.
    /// </summary>
    public Guid BackupId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// When the backup was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Description of what was backed up.
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Path to the backup folder.
    /// </summary>
    public required string BackupPath { get; set; }

    /// <summary>
    /// List of registry keys that were backed up.
    /// </summary>
    public List<RegistryBackupEntry> RegistryBackups { get; set; } = new();

    /// <summary>
    /// Name of the system restore point if created.
    /// </summary>
    public string? RestorePointName { get; set; }

    /// <summary>
    /// The tweaks that were applied in this session.
    /// </summary>
    public List<string> AppliedTweakIds { get; set; } = new();

    /// <summary>
    /// Windows build number when backup was created.
    /// </summary>
    public int WindowsBuild { get; set; }

    /// <summary>
    /// Whether this backup has been used to restore.
    /// </summary>
    public bool HasBeenRestored { get; set; }
}

/// <summary>
/// Information about a single registry key backup.
/// </summary>
public class RegistryBackupEntry
{
    /// <summary>
    /// The registry path that was backed up.
    /// </summary>
    public required string RegistryPath { get; set; }

    /// <summary>
    /// Path to the .reg file containing the backup.
    /// </summary>
    public required string BackupFilePath { get; set; }

    /// <summary>
    /// Whether the key existed before (false means it was created).
    /// </summary>
    public bool KeyExisted { get; set; }
}

/// <summary>
/// Undo plan that can be used to rollback all changes.
/// </summary>
public class UndoPlan
{
    /// <summary>
    /// Unique identifier linking to the backup.
    /// </summary>
    public Guid BackupId { get; set; }

    /// <summary>
    /// When the plan was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Human-readable description.
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Ordered list of undo steps.
    /// </summary>
    public List<UndoStep> Steps { get; set; } = new();
}

/// <summary>
/// A single step in an undo plan.
/// </summary>
public class UndoStep
{
    /// <summary>
    /// Order in which to execute this step.
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// The tweak ID this step undoes.
    /// </summary>
    public required string TweakId { get; set; }

    /// <summary>
    /// Description of what this step will do.
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// The type of undo action.
    /// </summary>
    public TweakActionType ActionType { get; set; }

    /// <summary>
    /// For registry: path to the .reg file to import.
    /// For other types: the specific undo data.
    /// </summary>
    public required string UndoData { get; set; }
}
