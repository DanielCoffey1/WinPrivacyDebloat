using WinPrivacyDebloat.Core.Services;
using Xunit;

namespace WinPrivacyDebloat.Tests;

public class PowerShellServiceTests
{
    [Theory]
    [InlineData("Disable-WindowsDefender")]
    [InlineData("Set-MpPreference -DisableRealtimeMonitoring $true")]
    [InlineData("Stop-Service -Name WinDefend")]
    [InlineData("Set-NetFirewallProfile -Enabled False")]
    [InlineData("netsh advfirewall set allprofiles state off")]
    [InlineData("Stop-Service -Name wuauserv -Force")]
    [InlineData("Set-Service -Name wuauserv -StartupType Disabled")]
    public void IsScriptSafe_BlocksDangerousCommands(string script)
    {
        // Arrange
        using var logger = new LoggingService();
        var service = new PowerShellService(logger);

        // Act
        var result = service.IsScriptSafe(script);

        // Assert
        Assert.False(result, $"Script should be blocked: {script}");
    }

    [Theory]
    [InlineData("Get-AppxPackage")]
    [InlineData("Remove-AppxPackage -Package 'Microsoft.BingNews'")]
    [InlineData("Get-Service -Name DiagTrack")]
    [InlineData("Set-Service -Name DiagTrack -StartupType Manual")]
    public void IsScriptSafe_AllowsSafeCommands(string script)
    {
        // Arrange
        using var logger = new LoggingService();
        var service = new PowerShellService(logger);

        // Act
        var result = service.IsScriptSafe(script);

        // Assert
        Assert.True(result, $"Script should be allowed: {script}");
    }

    [Fact]
    public async Task ExecuteScriptAsync_DryRunDoesNotExecute()
    {
        // Arrange
        using var logger = new LoggingService();
        var service = new PowerShellService(logger);
        var script = "Write-Output 'Test'";

        // Act
        var result = await service.ExecuteScriptAsync(script, "Test script", dryRun: true);

        // Assert
        Assert.True(result.Success);
        Assert.Contains("dry run", result.NewValue, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExecuteScriptAsync_BlocksUnsafeScript()
    {
        // Arrange
        using var logger = new LoggingService();
        var service = new PowerShellService(logger);
        var script = "Stop-Service -Name WinDefend";

        // Act
        var result = await service.ExecuteScriptAsync(script, "Unsafe script", dryRun: false);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("blocked", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }
}
