using WinPrivacyDebloat.Core.Models;
using WinPrivacyDebloat.Core.Services;
using Xunit;

namespace WinPrivacyDebloat.Tests;

public class TweakLoaderTests
{
    private List<Tweak> LoadTestTweaks(TweakLoader loader)
    {
        // Load from file in test output directory
        var filePath = Path.Combine(AppContext.BaseDirectory, "tweaks.json");
        return loader.LoadFromFile(filePath);
    }

    [Fact]
    public void LoadTweaks_ReturnsNonEmptyList()
    {
        // Arrange
        using var logger = new LoggingService();
        var loader = new TweakLoader(logger);

        // Act
        var tweaks = LoadTestTweaks(loader);

        // Assert
        Assert.NotNull(tweaks);
        Assert.NotEmpty(tweaks);
    }

    [Fact]
    public void LoadTweaks_AllTweaksHaveRequiredFields()
    {
        // Arrange
        using var logger = new LoggingService();
        var loader = new TweakLoader(logger);

        // Act
        var tweaks = LoadTestTweaks(loader);

        // Assert
        foreach (var tweak in tweaks)
        {
            Assert.False(string.IsNullOrEmpty(tweak.Id), $"Tweak missing ID");
            Assert.False(string.IsNullOrEmpty(tweak.Name), $"Tweak {tweak.Id} missing Name");
            Assert.False(string.IsNullOrEmpty(tweak.Description), $"Tweak {tweak.Id} missing Description");
            Assert.NotEmpty(tweak.ApplyActions);
        }
    }

    [Fact]
    public void LoadTweaks_HighRiskTweaksDefaultToOff()
    {
        // Arrange
        using var logger = new LoggingService();
        var loader = new TweakLoader(logger);

        // Act
        var tweaks = LoadTestTweaks(loader);
        var highRiskTweaks = tweaks.Where(t => t.Risk == RiskLevel.High);

        // Assert
        foreach (var tweak in highRiskTweaks)
        {
            Assert.False(tweak.DefaultEnabled,
                $"High-risk tweak '{tweak.Id}' should not be enabled by default");
        }
    }

    [Fact]
    public void LoadTweaks_NoDuplicateIds()
    {
        // Arrange
        using var logger = new LoggingService();
        var loader = new TweakLoader(logger);

        // Act
        var tweaks = LoadTestTweaks(loader);
        var ids = tweaks.Select(t => t.Id).ToList();

        // Assert
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void GetRecommended_ReturnsOnlyRecommendedTweaks()
    {
        // Arrange
        using var logger = new LoggingService();
        var loader = new TweakLoader(logger);
        LoadTestTweaks(loader); // Prime the cache

        // Act
        var recommended = loader.GetRecommended();

        // Assert
        Assert.All(recommended, t => Assert.True(t.IsRecommended));
    }

    [Fact]
    public void GetByCategory_FiltersCorrectly()
    {
        // Arrange
        using var logger = new LoggingService();
        var loader = new TweakLoader(logger);
        LoadTestTweaks(loader); // Prime the cache

        // Act
        var copilotTweaks = loader.GetByCategory(TweakCategory.Copilot);

        // Assert
        Assert.All(copilotTweaks, t => Assert.Equal(TweakCategory.Copilot, t.Category));
    }

    [Fact]
    public void Search_FindsMatchingTweaks()
    {
        // Arrange
        using var logger = new LoggingService();
        var loader = new TweakLoader(logger);
        LoadTestTweaks(loader); // Prime the cache

        // Act
        var results = loader.Search("telemetry");

        // Assert
        Assert.NotEmpty(results);
        Assert.All(results, t =>
            Assert.True(
                t.Name.Contains("telemetry", StringComparison.OrdinalIgnoreCase) ||
                t.Description.Contains("telemetry", StringComparison.OrdinalIgnoreCase)));
    }
}
