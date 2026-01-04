using System.Text.Json;
using Microsoft.Win32;
using SearchEngineChanger.Helpers;
using SearchEngineChanger.Models;

namespace SearchEngineChanger.BrowserModules;

/// <summary>
/// Microsoft Edge browser configuration module with hybrid approach:
/// Primary: Registry policies
/// Fallback: JSON Preferences file modification
/// </summary>
public static class EdgeModule
{
    private const string EdgePolicyPath = @"Software\Policies\Microsoft\Edge";
    private const string EdgePreferencesPath = @"Microsoft\Edge\User Data\Default\Preferences";
    private const string EdgeUserDataPath = @"Microsoft\Edge\User Data";

    /// <summary>
    /// Check if Edge is installed
    /// </summary>
    public static bool IsInstalled()
    {
        var edgePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            EdgeUserDataPath
        );
        return Directory.Exists(edgePath);
    }

    /// <summary>
    /// Configure Edge search engine using hybrid approach
    /// </summary>
    public static bool Configure(SearchEngineConfig config)
    {
        Logger.Info("Starting Edge configuration...");

        // Try policy method first (primary)
        if (TryPolicyMethod(config))
        {
            Logger.Info("Edge configured successfully using policy method");
            return true;
        }

        // Fallback to JSON file method
        if (TryJsonFileMethod(config))
        {
            Logger.Info("Edge configured successfully using JSON file method");
            return true;
        }

        Logger.Error("Edge configuration failed - both methods failed");
        return false;
    }

    /// <summary>
    /// Primary method: Configure via registry policies
    /// </summary>
    private static bool TryPolicyMethod(SearchEngineConfig config)
    {
        try
        {
            // Backup existing registry values
            var existingValues = new Dictionary<string, object>();
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
                using var key = baseKey.OpenSubKey(EdgePolicyPath, false);
                if (key != null)
                {
                    foreach (var valueName in key.GetValueNames())
                    {
                        if (valueName.StartsWith("DefaultSearchProvider"))
                        {
                            existingValues[valueName] = key.GetValue(valueName) ?? "";
                        }
                    }
                }
            }
            catch { }

            if (existingValues.Count > 0)
            {
                BackupHelper.BackupRegistry(RegistryHive.CurrentUser, EdgePolicyPath, existingValues);
            }

            // Write policy registry keys (same as Chrome, Edge is Chromium-based)
            RegistryHelper.WriteDword(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderEnabled", 1);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderName", config.DisplayName);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderKeyword", config.Keyword);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderSearchURL", config.SearchUrl);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderSuggestURL", config.SuggestUrl);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderIconURL", config.IconUrl);

            return true;
        }
        catch (Exception ex)
        {
            Logger.Error("Edge policy method failed", ex);
            return false;
        }
    }

    /// <summary>
    /// Fallback method: Configure via JSON Preferences file
    /// </summary>
    private static bool TryJsonFileMethod(SearchEngineConfig config)
    {
        try
        {
            var preferencesPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                EdgePreferencesPath
            );

            if (!File.Exists(preferencesPath))
            {
                Logger.Warning($"Edge Preferences file not found: {preferencesPath}");
                return false;
            }

            // Backup the Preferences file
            BackupHelper.BackupFile(preferencesPath);

            // Read existing preferences
            var json = FileHelper.ReadAllText(preferencesPath);
            if (string.IsNullOrEmpty(json))
            {
                Logger.Error("Edge Preferences file is empty");
                return false;
            }

            // Parse JSON
            var preferences = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json) 
                ?? new Dictionary<string, JsonElement>();

            // Create search provider data structure (same as Chrome)
            var templateUrlData = new Dictionary<string, object>
            {
                ["short_name"] = config.DisplayName,
                ["keyword"] = config.Keyword,
                ["url"] = config.SearchUrl,
                ["suggestions_url"] = config.SuggestUrl,
                ["favicon_url"] = config.IconUrl,
                ["safe_for_autoreplace"] = true,
                ["input_encodings"] = new[] { "UTF-8" }
            };

            var defaultSearchProviderData = new Dictionary<string, object>
            {
                ["template_url_data"] = templateUrlData
            };

            // Update preferences
            preferences["default_search_provider_data"] = JsonSerializer.Deserialize<JsonElement>(
                JsonSerializer.Serialize(defaultSearchProviderData)
            );
            preferences["default_search_provider"] = JsonSerializer.Deserialize<JsonElement>(
                JsonSerializer.Serialize(config.Keyword)
            );

            // Write back
            var updatedJson = JsonSerializer.Serialize(preferences, new JsonSerializerOptions 
            { 
                WriteIndented = true 
            });
            
            return FileHelper.WriteAllText(preferencesPath, updatedJson);
        }
        catch (Exception ex)
        {
            Logger.Error("Edge JSON file method failed", ex);
            return false;
        }
    }
}

