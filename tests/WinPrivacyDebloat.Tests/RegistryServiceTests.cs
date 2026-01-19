using WinPrivacyDebloat.Core.Services;
using Xunit;

namespace WinPrivacyDebloat.Tests;

public class RegistryServiceTests
{
    [Theory]
    [InlineData(@"HKLM\SOFTWARE\Policies\Microsoft\Windows Defender")]
    [InlineData(@"HKLM\SOFTWARE\Microsoft\Windows Defender")]
    [InlineData(@"HKLM\SOFTWARE\Policies\Microsoft\WindowsFirewall")]
    [InlineData(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate")]
    [InlineData(@"HKLM\SYSTEM\CurrentControlSet\Services\wuauserv")]
    [InlineData(@"HKLM\SYSTEM\CurrentControlSet\Control\Lsa")]
    public void IsPathAllowed_BlocksProtectedPaths(string path)
    {
        // Arrange
        using var logger = new LoggingService();
        var service = new RegistryService(logger);

        // Act
        var result = service.IsPathAllowed(path);

        // Assert
        Assert.False(result, $"Path {path} should be blocked");
    }

    [Theory]
    [InlineData(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot")]
    [InlineData(@"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager")]
    [InlineData(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent")]
    [InlineData(@"HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo")]
    public void IsPathAllowed_AllowsPrivacyPaths(string path)
    {
        // Arrange
        using var logger = new LoggingService();
        var service = new RegistryService(logger);

        // Act
        var result = service.IsPathAllowed(path);

        // Assert
        Assert.True(result, $"Path {path} should be allowed");
    }

    [Fact]
    public void SetValue_DryRunDoesNotModify()
    {
        // Arrange
        using var logger = new LoggingService();
        var service = new RegistryService(logger);
        var testPath = @"HKCU\Software\WinPrivacyDebloatTest";
        var testValue = "TestValue";

        // Act
        var result = service.SetValue(testPath, testValue, "1", Core.Models.RegistryValueType.DWord, dryRun: true);

        // Assert
        Assert.True(result.Success);
        Assert.Contains("dry run", result.NewValue, StringComparison.OrdinalIgnoreCase);

        // Verify value was not actually set
        var (exists, _, _) = service.GetValue(testPath, testValue);
        Assert.False(exists);
    }

    [Fact]
    public void DeleteValue_DryRunDoesNotDelete()
    {
        // Arrange
        using var logger = new LoggingService();
        var service = new RegistryService(logger);
        var testPath = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer";
        var testValue = "NonExistentTestValue";

        // Act
        var result = service.DeleteValue(testPath, testValue, dryRun: true);

        // Assert
        Assert.True(result.Success);
    }
}
