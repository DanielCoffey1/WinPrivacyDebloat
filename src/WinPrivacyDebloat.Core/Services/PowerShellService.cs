using System.Diagnostics;
using WinPrivacyDebloat.Core.Models;

namespace WinPrivacyDebloat.Core.Services;

/// <summary>
/// Executes PowerShell commands for operations that require it.
/// Only uses documented cmdlets and official Microsoft methods.
/// </summary>
public class PowerShellService
{
    private readonly LoggingService _logger;

    /// <summary>
    /// Blocked cmdlets that should never be executed for safety.
    /// </summary>
    private static readonly HashSet<string> BlockedCmdlets = new(StringComparer.OrdinalIgnoreCase)
    {
        // Disable-WindowsOptionalFeature for security features
        "Disable-WindowsDefender",
        "Set-MpPreference -DisableRealtimeMonitoring",
        "Stop-Service -Name WinDefend",
        "Stop-Service -Name SecurityHealthService",

        // Never disable firewall
        "Set-NetFirewallProfile -Enabled False",
        "netsh advfirewall set allprofiles state off",

        // Never disable updates completely
        "Stop-Service -Name wuauserv -Force",
        "Set-Service -Name wuauserv -StartupType Disabled",
    };

    public PowerShellService(LoggingService logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Validates that a PowerShell script doesn't contain blocked commands.
    /// </summary>
    public bool IsScriptSafe(string script)
    {
        var scriptLower = script.ToLowerInvariant();

        foreach (var blocked in BlockedCmdlets)
        {
            if (scriptLower.Contains(blocked.ToLowerInvariant()))
            {
                _logger.LogWarning($"Script blocked: contains '{blocked}'");
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Executes a PowerShell script and returns the result.
    /// </summary>
    public async Task<ActionResult> ExecuteScriptAsync(
        string script,
        string description,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        var result = new ActionResult
        {
            Description = description
        };

        // Validate script safety
        if (!IsScriptSafe(script))
        {
            result.Success = false;
            result.ErrorMessage = "Script contains blocked commands";
            return result;
        }

        if (dryRun)
        {
            result.Success = true;
            result.NewValue = "(dry run - script not executed)";
            _logger.LogInfo($"Dry run: {description}");
            _logger.LogInfo($"Script: {script}");
            return result;
        }

        try
        {
            _logger.LogInfo($"Executing PowerShell: {description}");
            _logger.LogInfo($"Script: {script}");

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{EscapeForCommandLine(script)}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = Process.Start(psi);
            if (process == null)
            {
                result.Success = false;
                result.ErrorMessage = "Failed to start PowerShell process";
                return result;
            }

            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

            await process.WaitForExitAsync(cancellationToken);

            var output = await outputTask;
            var error = await errorTask;

            if (process.ExitCode == 0)
            {
                result.Success = true;
                result.NewValue = string.IsNullOrWhiteSpace(output) ? "(completed)" : output.Trim();
                _logger.LogInfo($"PowerShell completed: {result.NewValue}");
            }
            else
            {
                result.Success = false;
                result.ErrorMessage = string.IsNullOrWhiteSpace(error) ? $"Exit code: {process.ExitCode}" : error.Trim();
                _logger.LogError($"PowerShell failed: {result.ErrorMessage}");
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
            _logger.LogError($"PowerShell execution error", ex);
        }

        return result;
    }

    /// <summary>
    /// Gets a list of installed AppX packages for the current user.
    /// </summary>
    public async Task<List<InstalledApp>> GetInstalledAppsAsync(CancellationToken cancellationToken = default)
    {
        var apps = new List<InstalledApp>();

        try
        {
            var script = "Get-AppxPackage | Select-Object Name, PackageFullName, PackageFamilyName, Publisher, Version, IsFramework | ConvertTo-Json -Compress";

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
                var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
                await process.WaitForExitAsync(cancellationToken);

                if (!string.IsNullOrWhiteSpace(output))
                {
                    apps = ParseAppxOutput(output);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to get installed apps", ex);
        }

        return apps;
    }

    /// <summary>
    /// Removes an AppX package for the current user.
    /// </summary>
    public async Task<ActionResult> RemoveAppxPackageAsync(
        string packageFullName,
        string displayName,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        var result = new ActionResult
        {
            Description = $"Remove app: {displayName}"
        };

        // Safety check - never remove framework packages via this method
        if (packageFullName.Contains("Framework", StringComparison.OrdinalIgnoreCase) ||
            packageFullName.Contains("VCLibs", StringComparison.OrdinalIgnoreCase) ||
            packageFullName.Contains(".NET", StringComparison.OrdinalIgnoreCase))
        {
            result.Success = false;
            result.ErrorMessage = "Cannot remove framework packages";
            return result;
        }

        if (dryRun)
        {
            result.Success = true;
            result.NewValue = "(dry run - app not removed)";
            return result;
        }

        // Use Get-AppxPackage to find by name pattern, then pipe to Remove-AppxPackage
        // This handles both full package names and package name patterns (e.g., "Microsoft.Copilot")
        // Also remove the provisioned package to prevent reinstallation for new users
        var escapedName = packageFullName.Replace("'", "''");
        var script = $@"
$ErrorActionPreference = 'SilentlyContinue'
# Remove for current user
Get-AppxPackage -Name '*{escapedName}*' | Remove-AppxPackage
# Remove for all users
Get-AppxPackage -Name '*{escapedName}*' -AllUsers | Remove-AppxPackage -AllUsers
# Remove provisioned package to prevent reinstallation
Get-AppxProvisionedPackage -Online | Where-Object {{ $_.PackageName -like '*{escapedName}*' }} | ForEach-Object {{ Remove-AppxProvisionedPackage -Online -PackageName $_.PackageName }}
Write-Output 'Completed'
";
        return await ExecuteScriptAsync(script, $"Remove {displayName}", dryRun, cancellationToken);
    }

    /// <summary>
    /// Gets the startup type of a Windows service.
    /// </summary>
    public async Task<ServiceStartupType?> GetServiceStartupTypeAsync(
        string serviceName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var script = $"(Get-Service -Name '{serviceName}' -ErrorAction SilentlyContinue).StartType";

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{script}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };

            using var process = Process.Start(psi);
            if (process != null)
            {
                var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
                await process.WaitForExitAsync(cancellationToken);

                return output.Trim().ToLowerInvariant() switch
                {
                    "automatic" => ServiceStartupType.Automatic,
                    "manual" => ServiceStartupType.Manual,
                    "disabled" => ServiceStartupType.Disabled,
                    _ => null
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Could not get service startup type for {serviceName}: {ex.Message}");
        }

        return null;
    }

    /// <summary>
    /// Sets the startup type of a Windows service.
    /// </summary>
    public async Task<ActionResult> SetServiceStartupTypeAsync(
        string serviceName,
        ServiceStartupType startupType,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        var result = new ActionResult
        {
            Description = $"Set service '{serviceName}' startup type to {startupType}"
        };

        // Get current startup type
        var currentType = await GetServiceStartupTypeAsync(serviceName, cancellationToken);
        result.PreviousValue = currentType?.ToString() ?? "Unknown";

        if (dryRun)
        {
            result.Success = true;
            result.NewValue = $"{startupType} (dry run)";
            return result;
        }

        var typeStr = startupType switch
        {
            ServiceStartupType.Automatic => "Automatic",
            ServiceStartupType.AutomaticDelayedStart => "AutomaticDelayedStart",
            ServiceStartupType.Manual => "Manual",
            ServiceStartupType.Disabled => "Disabled",
            _ => throw new ArgumentException($"Invalid startup type: {startupType}")
        };

        var script = $"Set-Service -Name '{serviceName}' -StartupType {typeStr}";
        var execResult = await ExecuteScriptAsync(script, result.Description, false, cancellationToken);

        result.Success = execResult.Success;
        result.NewValue = execResult.Success ? typeStr : execResult.ErrorMessage;
        result.ErrorMessage = execResult.ErrorMessage;

        return result;
    }

    private static string EscapeForCommandLine(string script)
    {
        // Escape double quotes for command line
        return script.Replace("\"", "\\\"");
    }

    private List<InstalledApp> ParseAppxOutput(string json)
    {
        var apps = new List<InstalledApp>();

        try
        {
            // Handle both array and single object responses
            json = json.Trim();
            if (!json.StartsWith("["))
            {
                json = $"[{json}]";
            }

            using var doc = System.Text.Json.JsonDocument.Parse(json);
            foreach (var element in doc.RootElement.EnumerateArray())
            {
                var name = element.GetProperty("Name").GetString() ?? "";
                var fullName = element.GetProperty("PackageFullName").GetString() ?? "";
                var familyName = element.GetProperty("PackageFamilyName").GetString() ?? "";
                var isFramework = element.TryGetProperty("IsFramework", out var fw) && fw.GetBoolean();

                apps.Add(new InstalledApp
                {
                    PackageFullName = fullName,
                    PackageFamilyName = familyName,
                    DisplayName = name,
                    Publisher = element.TryGetProperty("Publisher", out var pub) ? pub.GetString() : null,
                    Version = element.TryGetProperty("Version", out var ver) ? ver.GetString() : null,
                    IsFramework = isFramework,
                    IsSafeToRemove = !isFramework && IsSafeToRemoveApp(name)
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Failed to parse AppX output: {ex.Message}");
        }

        return apps;
    }

    private static bool IsSafeToRemoveApp(string appName)
    {
        // Apps that should never be removed
        var protectedApps = new[]
        {
            "Microsoft.WindowsStore",
            "Microsoft.DesktopAppInstaller",
            "Microsoft.VCLibs",
            "Microsoft.NET",
            "Microsoft.WindowsTerminal",
            "Microsoft.WindowsCalculator",
            "Microsoft.Windows.Photos", // Some users need this
            "Microsoft.HEIFImageExtension",
            "Microsoft.HEVCVideoExtension",
            "Microsoft.VP9VideoExtensions",
            "Microsoft.WebMediaExtensions",
            "Microsoft.WebpImageExtension",
        };

        return !protectedApps.Any(p => appName.Contains(p, StringComparison.OrdinalIgnoreCase));
    }
}
