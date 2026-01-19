using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using WinPrivacyDebloat.Core.Models;

namespace WinPrivacyDebloat.Core.Services;

/// <summary>
/// Loads tweak definitions from the embedded JSON rules file.
/// </summary>
public class TweakLoader
{
    private readonly LoggingService _logger;
    private List<Tweak>? _cachedTweaks;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) }
    };

    public TweakLoader(LoggingService logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Loads all tweaks from the embedded JSON file.
    /// </summary>
    public List<Tweak> LoadTweaks()
    {
        if (_cachedTweaks != null)
        {
            return _cachedTweaks;
        }

        _logger.LogInfo("Loading tweak definitions...");

        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = "WinPrivacyDebloat.Core.Data.tweaks.json";

            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                _logger.LogWarning($"Could not find embedded resource: {resourceName}");
                _logger.LogInfo("Available resources: " + string.Join(", ", assembly.GetManifestResourceNames()));

                // Try loading from file as fallback
                return LoadFromFile();
            }

            using var reader = new StreamReader(stream);
            var json = reader.ReadToEnd();

            var container = JsonSerializer.Deserialize<TweakContainer>(json, JsonOptions);
            if (container?.Tweaks == null)
            {
                _logger.LogWarning("Failed to deserialize tweaks");
                return new List<Tweak>();
            }

            _cachedTweaks = container.Tweaks;
            _logger.LogInfo($"Loaded {_cachedTweaks.Count} tweaks");

            // Validate tweaks
            ValidateTweaks(_cachedTweaks);

            return _cachedTweaks;
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to load tweaks", ex);
            return new List<Tweak>();
        }
    }

    /// <summary>
    /// Loads tweaks from an external file (for development/testing).
    /// </summary>
    public List<Tweak> LoadFromFile(string? path = null)
    {
        path ??= Path.Combine(AppContext.BaseDirectory, "tweaks.json");

        if (!File.Exists(path))
        {
            _logger.LogWarning($"Tweaks file not found: {path}");
            return new List<Tweak>();
        }

        try
        {
            var json = File.ReadAllText(path);
            var container = JsonSerializer.Deserialize<TweakContainer>(json, JsonOptions);

            if (container?.Tweaks == null)
            {
                return new List<Tweak>();
            }

            _cachedTweaks = container.Tweaks;
            _logger.LogInfo($"Loaded {_cachedTweaks.Count} tweaks from file");

            return _cachedTweaks;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to load tweaks from {path}", ex);
            return new List<Tweak>();
        }
    }

    /// <summary>
    /// Gets tweaks by category.
    /// </summary>
    public List<Tweak> GetByCategory(TweakCategory category)
    {
        return LoadTweaks().Where(t => t.Category == category).ToList();
    }

    /// <summary>
    /// Gets only recommended tweaks.
    /// </summary>
    public List<Tweak> GetRecommended()
    {
        return LoadTweaks().Where(t => t.IsRecommended).ToList();
    }

    /// <summary>
    /// Gets tweaks by risk level.
    /// </summary>
    public List<Tweak> GetByRiskLevel(RiskLevel maxRisk)
    {
        return LoadTweaks().Where(t => t.Risk <= maxRisk).ToList();
    }

    /// <summary>
    /// Searches tweaks by name or description.
    /// </summary>
    public List<Tweak> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return LoadTweaks();
        }

        query = query.ToLowerInvariant();
        return LoadTweaks()
            .Where(t =>
                t.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                t.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private void ValidateTweaks(List<Tweak> tweaks)
    {
        var ids = new HashSet<string>();

        foreach (var tweak in tweaks)
        {
            // Check for duplicate IDs
            if (!ids.Add(tweak.Id))
            {
                _logger.LogWarning($"Duplicate tweak ID: {tweak.Id}");
            }

            // Validate high-risk tweaks default to off
            if (tweak.Risk == RiskLevel.High && tweak.DefaultEnabled)
            {
                _logger.LogWarning($"High-risk tweak '{tweak.Id}' should not default to enabled");
                tweak.DefaultEnabled = false;
            }

            // Validate actions exist
            if (tweak.ApplyActions.Count == 0)
            {
                _logger.LogWarning($"Tweak '{tweak.Id}' has no apply actions");
            }
        }
    }

    /// <summary>
    /// Container class for JSON deserialization.
    /// </summary>
    private class TweakContainer
    {
        public string? Version { get; set; }
        public string? Description { get; set; }
        public List<Tweak>? Tweaks { get; set; }
    }
}
