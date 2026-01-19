using Microsoft.Win32;
using WinPrivacyDebloat.Core.Models;

namespace WinPrivacyDebloat.Core.Services;

/// <summary>
/// Provides type-safe registry operations with validation and logging.
/// All registry modifications go through this service for consistency and safety.
/// </summary>
public class RegistryService
{
    private readonly LoggingService _logger;

    /// <summary>
    /// List of registry paths that are NEVER allowed to be modified.
    /// These protect critical system security and functionality.
    /// </summary>
    private static readonly HashSet<string> BlockedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        // Windows Defender - NEVER disable
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows Defender",
        @"HKLM\SOFTWARE\Microsoft\Windows Defender",

        // Windows Firewall - NEVER disable
        @"HKLM\SOFTWARE\Policies\Microsoft\WindowsFirewall",
        @"HKLM\SYSTEM\CurrentControlSet\Services\MpsSvc",

        // Windows Update - NEVER disable
        @"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate",
        @"HKLM\SYSTEM\CurrentControlSet\Services\wuauserv",

        // BitLocker - NEVER modify
        @"HKLM\SOFTWARE\Policies\Microsoft\FVE",
        @"HKLM\SYSTEM\CurrentControlSet\Services\BDESVC",

        // SmartScreen - NEVER disable
        @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\SmartScreenEnabled",

        // Core system services
        @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip",
        @"HKLM\SYSTEM\CurrentControlSet\Services\Dnscache",
        @"HKLM\SYSTEM\CurrentControlSet\Services\LanmanServer",
        @"HKLM\SYSTEM\CurrentControlSet\Services\LanmanWorkstation",

        // Authentication and security
        @"HKLM\SYSTEM\CurrentControlSet\Control\Lsa",
        @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication",
    };

    public RegistryService(LoggingService logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Checks if a registry path is allowed to be modified.
    /// </summary>
    public bool IsPathAllowed(string registryPath)
    {
        // Normalize path
        registryPath = NormalizePath(registryPath);

        // Check against blocklist
        foreach (var blocked in BlockedPaths)
        {
            if (registryPath.StartsWith(blocked, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning($"Blocked access to protected registry path: {registryPath}");
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Gets the current value of a registry key.
    /// </summary>
    public (bool exists, object? value, RegistryValueKind kind) GetValue(string registryPath, string valueName)
    {
        try
        {
            var (hive, subKey) = ParseRegistryPath(registryPath);
            using var key = hive.OpenSubKey(subKey);

            if (key == null)
            {
                return (false, null, RegistryValueKind.None);
            }

            var value = key.GetValue(valueName);
            if (value == null)
            {
                return (false, null, RegistryValueKind.None);
            }

            var kind = key.GetValueKind(valueName);
            return (true, value, kind);
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Error reading registry {registryPath}\\{valueName}: {ex.Message}");
            return (false, null, RegistryValueKind.None);
        }
    }

    /// <summary>
    /// Sets a registry value, creating the key if it doesn't exist.
    /// </summary>
    public ActionResult SetValue(
        string registryPath,
        string valueName,
        string valueData,
        RegistryValueType valueType,
        bool dryRun = false)
    {
        var result = new ActionResult
        {
            Description = $"Set {registryPath}\\{valueName} = {valueData}"
        };

        // Validate path is allowed
        if (!IsPathAllowed(registryPath))
        {
            result.Success = false;
            result.ErrorMessage = "Registry path is protected and cannot be modified";
            return result;
        }

        try
        {
            var (hive, subKey) = ParseRegistryPath(registryPath);

            // Get previous value
            var (exists, previousValue, _) = GetValue(registryPath, valueName);
            result.PreviousValue = exists ? previousValue?.ToString() : "(not set)";

            if (dryRun)
            {
                result.Success = true;
                result.NewValue = $"{valueData} (dry run)";
                return result;
            }

            // Create/open key with write access
            using var key = hive.CreateSubKey(subKey, writable: true);
            if (key == null)
            {
                result.Success = false;
                result.ErrorMessage = "Could not create or open registry key";
                return result;
            }

            // Convert value based on type
            var (convertedValue, kind) = ConvertValue(valueData, valueType);

            // Set the value
            key.SetValue(valueName, convertedValue, kind);

            result.Success = true;
            result.NewValue = valueData;

            _logger.LogInfo($"Registry set: {registryPath}\\{valueName} = {valueData} (was: {result.PreviousValue})");
        }
        catch (UnauthorizedAccessException)
        {
            result.Success = false;
            result.ErrorMessage = "Access denied. Administrator privileges required.";
            _logger.LogError($"Access denied setting {registryPath}\\{valueName}");
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
            _logger.LogError($"Error setting registry value", ex);
        }

        return result;
    }

    /// <summary>
    /// Deletes a registry value.
    /// </summary>
    public ActionResult DeleteValue(string registryPath, string valueName, bool dryRun = false)
    {
        var result = new ActionResult
        {
            Description = $"Delete {registryPath}\\{valueName}"
        };

        if (!IsPathAllowed(registryPath))
        {
            result.Success = false;
            result.ErrorMessage = "Registry path is protected and cannot be modified";
            return result;
        }

        try
        {
            var (hive, subKey) = ParseRegistryPath(registryPath);

            // Get previous value
            var (exists, previousValue, _) = GetValue(registryPath, valueName);
            result.PreviousValue = exists ? previousValue?.ToString() : "(not set)";

            if (!exists)
            {
                result.Success = true;
                result.NewValue = "(already deleted)";
                return result;
            }

            if (dryRun)
            {
                result.Success = true;
                result.NewValue = "(deleted - dry run)";
                return result;
            }

            using var key = hive.OpenSubKey(subKey, writable: true);
            key?.DeleteValue(valueName, throwOnMissingValue: false);

            result.Success = true;
            result.NewValue = "(deleted)";

            _logger.LogInfo($"Registry deleted: {registryPath}\\{valueName} (was: {result.PreviousValue})");
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
            _logger.LogError($"Error deleting registry value", ex);
        }

        return result;
    }

    /// <summary>
    /// Checks if a registry key exists.
    /// </summary>
    public bool KeyExists(string registryPath)
    {
        try
        {
            var (hive, subKey) = ParseRegistryPath(registryPath);
            using var key = hive.OpenSubKey(subKey);
            return key != null;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Gets all values in a registry key.
    /// </summary>
    public Dictionary<string, (object value, RegistryValueKind kind)> GetAllValues(string registryPath)
    {
        var values = new Dictionary<string, (object, RegistryValueKind)>();

        try
        {
            var (hive, subKey) = ParseRegistryPath(registryPath);
            using var key = hive.OpenSubKey(subKey);

            if (key != null)
            {
                foreach (var name in key.GetValueNames())
                {
                    var value = key.GetValue(name);
                    var kind = key.GetValueKind(name);
                    if (value != null)
                    {
                        values[name] = (value, kind);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Error reading registry key {registryPath}: {ex.Message}");
        }

        return values;
    }

    private static string NormalizePath(string path)
    {
        // Normalize hive names
        return path
            .Replace("HKEY_LOCAL_MACHINE", "HKLM")
            .Replace("HKEY_CURRENT_USER", "HKCU")
            .Replace("HKEY_CLASSES_ROOT", "HKCR")
            .Replace("HKEY_USERS", "HKU")
            .TrimEnd('\\');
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

    private static (object value, RegistryValueKind kind) ConvertValue(string data, RegistryValueType type)
    {
        return type switch
        {
            RegistryValueType.DWord => (int.Parse(data), RegistryValueKind.DWord),
            RegistryValueType.QWord => (long.Parse(data), RegistryValueKind.QWord),
            RegistryValueType.String => (data, RegistryValueKind.String),
            RegistryValueType.ExpandString => (data, RegistryValueKind.ExpandString),
            RegistryValueType.MultiString => (data.Split('|'), RegistryValueKind.MultiString),
            RegistryValueType.Binary => (Convert.FromHexString(data.Replace(" ", "")), RegistryValueKind.Binary),
            _ => throw new ArgumentException($"Unknown registry value type: {type}")
        };
    }
}
