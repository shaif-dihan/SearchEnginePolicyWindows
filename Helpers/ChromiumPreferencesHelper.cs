using System.Text.Json;
using System.Text.Json.Nodes;
using SearchEngineChanger.Models;

namespace SearchEngineChanger.Helpers;

/// <summary>
/// Shared helpers for Chromium-based browsers (Chrome/Edge) Preferences modifications.
/// </summary>
public static class ChromiumPreferencesHelper
{
    private static JsonObject BuildTemplateData(SearchEngineConfig config)
    {
        return new JsonObject
        {
            ["short_name"] = config.DisplayName,
            ["keyword"] = config.Keyword,
            ["favicon_url"] = config.IconUrl,
            ["url"] = config.SearchUrl,
            ["suggestions_url"] = config.SuggestUrl,
            ["is_default"] = true,
            ["safe_for_autoreplace"] = true,
            ["input_encodings"] = new JsonArray("UTF-8")
        };
    }

    public static IEnumerable<string> EnumerateProfilePreferencesFiles(string userDataDir)
    {
        if (!Directory.Exists(userDataDir))
            yield break;

        // Common profile folder patterns:
        // - Default
        // - Profile 1, Profile 2, ...
        // - Guest Profile
        var dirs = Directory.GetDirectories(userDataDir);
        foreach (var dir in dirs)
        {
            var name = Path.GetFileName(dir);
            if (string.Equals(name, "Default", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Profile ", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "Guest Profile", StringComparison.OrdinalIgnoreCase))
            {
                var prefsPath = Path.Combine(dir, "Preferences");
                if (File.Exists(prefsPath))
                    yield return prefsPath;
            }
        }

        // Also handle the "Default" Preferences at the exact expected location if present.
        var defaultPrefs = Path.Combine(userDataDir, "Default", "Preferences");
        if (File.Exists(defaultPrefs))
            yield return defaultPrefs;
    }

    /// <summary>
    /// Updates a Chromium Preferences JSON file to set the default search provider.
    /// Caller should ensure the browser is closed; if it's still running, this will refuse.
    /// </summary>
    public static bool TryUpdatePreferencesFile(string preferencesPath, string processName, SearchEngineConfig config)
    {
        try
        {
            if (!File.Exists(preferencesPath))
                return false;

            // Don't force-close inside the module; main program handles process management.
            if (ProcessHelper.IsBrowserRunning(processName))
            {
                Logger.Warning($"{processName} is running; refusing to edit Preferences to avoid being overwritten.");
                return false;
            }

            BackupHelper.BackupFile(preferencesPath);

            var json = FileHelper.ReadAllText(preferencesPath);
            if (string.IsNullOrEmpty(json))
            {
                Logger.Error($"Preferences file is empty: {preferencesPath}");
                return false;
            }

            var node = JsonNode.Parse(json);
            if (node is not JsonObject root)
            {
                Logger.Error($"Preferences JSON root is not an object: {preferencesPath}");
                return false;
            }

            // Important: JsonNode instances can only have a single parent.
            // So we must create a fresh template object each time we attach it.

            // Modern structure
            if (root["default_search_provider"] is not JsonObject dsp)
            {
                dsp = new JsonObject();
                root["default_search_provider"] = dsp;
            }

            dsp["enabled"] = true;
            dsp["template_url_data"] = BuildTemplateData(config);

            // Legacy compatibility
            if (root["default_search_provider_data"] is not JsonObject legacy)
            {
                legacy = new JsonObject();
                root["default_search_provider_data"] = legacy;
            }
            legacy["template_url_data"] = BuildTemplateData(config);

            // Additional keyword hint used by some builds
            root["default_search_provider_keyword"] = config.Keyword;

            if (root["managed_default_search"] is JsonObject managed)
            {
                managed["template_url_data"] = BuildTemplateData(config);
            }

            var updatedJson = root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
            var ok = FileHelper.WriteAllText(preferencesPath, updatedJson);
            if (ok)
                Logger.Info($"Preferences updated: {preferencesPath}");
            return ok;
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to update Preferences: {preferencesPath}", ex);
            return false;
        }
    }
}


