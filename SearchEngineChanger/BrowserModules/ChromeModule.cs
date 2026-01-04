using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Win32;
using SearchEngineChanger.Helpers;
using SearchEngineChanger.Models;

namespace SearchEngineChanger.BrowserModules;

/// <summary>
/// Chrome browser configuration module with hybrid approach:
/// Primary: Registry policies
/// Fallback: JSON Preferences file modification
/// </summary>
public static class ChromeModule
{
    private const string ChromePolicyPath = @"Software\Policies\Google\Chrome";
    private const string ChromePreferencesPath = @"Google\Chrome\User Data\Default\Preferences";
    private const string ChromeUserDataPath = @"Google\Chrome\User Data";

    /// <summary>
    /// Check if Chrome is installed
    /// </summary>
    public static bool IsInstalled()
    {
        var chromePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            ChromeUserDataPath
        );
        return Directory.Exists(chromePath);
    }

    /// <summary>
    /// Configure Chrome search engine using hybrid approach
    /// </summary>
    public static bool Configure(SearchEngineConfig config)
    {
        Logger.Info("Starting Chrome configuration...");

        bool policySuccess = false;
        bool jsonSuccess = false;

        // Try policy method (both HKEY_CURRENT_USER and HKEY_LOCAL_MACHINE)
        policySuccess = TryPolicyMethod(config);

        // Always try JSON file method as well (Chrome sometimes ignores policies)
        jsonSuccess = TryJsonFileMethod(config);

        if (policySuccess || jsonSuccess)
        {
            Logger.Info($"Chrome configured - Policy: {policySuccess}, JSON: {jsonSuccess}");
            return true;
        }

        Logger.Error("Chrome configuration failed - both methods failed");
        return false;
    }

    /// <summary>
    /// Primary method: Configure via registry policies
    /// Tries both HKEY_CURRENT_USER and HKEY_LOCAL_MACHINE
    /// </summary>
    private static bool TryPolicyMethod(SearchEngineConfig config)
    {
        bool currentUserSuccess = false;
        bool localMachineSuccess = false;

        // Try HKEY_CURRENT_USER first
        try
        {
            // Backup existing registry values
            var existingValues = new Dictionary<string, object>();
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
                using var key = baseKey.OpenSubKey(ChromePolicyPath, false);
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
                BackupHelper.BackupRegistry(RegistryHive.CurrentUser, ChromePolicyPath, existingValues);
            }

            // Write policy registry keys to HKEY_CURRENT_USER
            RegistryHelper.WriteDword(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderEnabled", 1);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderName", config.DisplayName);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderKeyword", config.Keyword);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderSearchURL", config.SearchUrl);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderSuggestURL", config.SuggestUrl);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderIconURL", config.IconUrl);
            currentUserSuccess = true;
            Logger.Info("Chrome policies written to HKEY_CURRENT_USER");
        }
        catch (Exception ex)
        {
            Logger.Error("Chrome policy method (CurrentUser) failed", ex);
        }

        // Also try HKEY_LOCAL_MACHINE (Chrome often respects this more)
        try
        {
            // Backup existing registry values
            var existingValues = new Dictionary<string, object>();
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var key = baseKey.OpenSubKey(ChromePolicyPath, false);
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
                BackupHelper.BackupRegistry(RegistryHive.LocalMachine, ChromePolicyPath, existingValues);
            }

            // Write policy registry keys to HKEY_LOCAL_MACHINE
            RegistryHelper.WriteDword(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderEnabled", 1);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderName", config.DisplayName);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderKeyword", config.Keyword);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderSearchURL", config.SearchUrl);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderSuggestURL", config.SuggestUrl);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderIconURL", config.IconUrl);
            localMachineSuccess = true;
            Logger.Info("Chrome policies written to HKEY_LOCAL_MACHINE");
        }
        catch (Exception ex)
        {
            Logger.Error("Chrome policy method (LocalMachine) failed", ex);
        }

        return currentUserSuccess || localMachineSuccess;
    }

    /// <summary>
    /// Fallback method: Configure via JSON Preferences file
    /// This is the PRIMARY method for Chrome on non-managed devices since policies are blocked
    /// </summary>
    private static bool TryJsonFileMethod(SearchEngineConfig config)
    {
        try
        {
            var preferencesPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                ChromePreferencesPath
            );

            if (!File.Exists(preferencesPath))
            {
                Logger.Warning($"Chrome Preferences file not found: {preferencesPath}");
                return false;
            }

            // CRITICAL: Ensure Chrome is completely closed
            var chromeProcesses = System.Diagnostics.Process.GetProcessesByName("chrome");
            if (chromeProcesses.Length > 0)
            {
                Logger.Warning("Chrome processes still running - changes may be overwritten");
                foreach (var proc in chromeProcesses)
                {
                    try { proc.Kill(); } catch { }
                }
                System.Threading.Thread.Sleep(1000); // Wait for processes to terminate
            }

            // Backup the Preferences file
            BackupHelper.BackupFile(preferencesPath);

            // Read existing preferences
            var json = FileHelper.ReadAllText(preferencesPath);
            if (string.IsNullOrEmpty(json))
            {
                Logger.Error("Chrome Preferences file is empty");
                return false;
            }

            // Parse JSON using JsonNode for mutable operations
            var node = System.Text.Json.Nodes.JsonNode.Parse(json);
            if (node == null)
            {
                Logger.Error("Failed to parse Chrome Preferences JSON");
                return false;
            }

            // Create the template URL data object with correct structure
            var templateData = new System.Text.Json.Nodes.JsonObject
            {
                ["short_name"] = config.DisplayName,
                ["keyword"] = config.Keyword,
                ["favicon_url"] = config.IconUrl,
                ["url"] = config.SearchUrl,
                ["suggestions_url"] = config.SuggestUrl,
                ["is_default"] = true, // Critical: marks this as the default
                ["safe_for_autoreplace"] = true,
                ["input_encodings"] = new System.Text.Json.Nodes.JsonArray("UTF-8")
            };

            // Modern Chrome structure (2023+)
            // Set default_search_provider object - check if it exists and is an object
            JsonObject? defaultSearchProvider = null;
            if (node["default_search_provider"] != null && node["default_search_provider"] is JsonObject existingObj)
            {
                defaultSearchProvider = existingObj;
            }
            else
            {
                // Create new object if it doesn't exist or is wrong type
                defaultSearchProvider = new System.Text.Json.Nodes.JsonObject();
                node["default_search_provider"] = defaultSearchProvider;
            }

            defaultSearchProvider["enabled"] = true;
            defaultSearchProvider["template_url_data"] = templateData;

            // Also set the legacy default_search_provider_data for compatibility
            // Check if it exists and is an object
            JsonObject? legacyData = null;
            if (node["default_search_provider_data"] != null && node["default_search_provider_data"] is JsonObject existingLegacy)
            {
                legacyData = existingLegacy;
            }
            else
            {
                legacyData = new System.Text.Json.Nodes.JsonObject();
                node["default_search_provider_data"] = legacyData;
            }
            legacyData["template_url_data"] = templateData;

            // Set the keyword as default (this might be a string, so just overwrite it)
            node["default_search_provider_keyword"] = config.Keyword;

            // Optional: Update managed_default_search if present
            if (node["managed_default_search"] != null && node["managed_default_search"] is JsonObject managedObj)
            {
                managedObj["template_url_data"] = templateData;
            }

            // Write back with proper formatting
            var updatedJson = node.ToJsonString(new JsonSerializerOptions 
            { 
                WriteIndented = true 
            });
            
            var success = FileHelper.WriteAllText(preferencesPath, updatedJson);
            
            if (success)
            {
                Logger.Info("Chrome JSON Preferences updated successfully");
            }
            
            return success;
        }
        catch (Exception ex)
        {
            Logger.Error("Chrome JSON file method failed", ex);
            return false;
        }
    }
}

