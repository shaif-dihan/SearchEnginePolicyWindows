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
    private const string ChromeUserDataPath = @"Google\Chrome\User Data";

    private static readonly string[] PolicyValueNames =
    {
        "DefaultSearchProviderEnabled",
        "DefaultSearchProviderName",
        "DefaultSearchProviderKeyword",
        "DefaultSearchProviderSearchURL",
        "DefaultSearchProviderSuggestURL"
    };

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
            BackupHelper.BackupRegistryValues(RegistryHive.CurrentUser, ChromePolicyPath, PolicyValueNames);

            // Write policy registry keys to HKEY_CURRENT_USER
            RegistryHelper.WriteDword(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderEnabled", 1);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderName", config.DisplayName);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderKeyword", config.Keyword);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderSearchURL", config.SearchUrl);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, ChromePolicyPath, "DefaultSearchProviderSuggestURL", config.SuggestUrl);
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
            BackupHelper.BackupRegistryValues(RegistryHive.LocalMachine, ChromePolicyPath, PolicyValueNames);

            // Write policy registry keys to HKEY_LOCAL_MACHINE
            RegistryHelper.WriteDword(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderEnabled", 1);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderName", config.DisplayName);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderKeyword", config.Keyword);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderSearchURL", config.SearchUrl);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, ChromePolicyPath, "DefaultSearchProviderSuggestURL", config.SuggestUrl);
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
            var userDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                ChromeUserDataPath
            );

            var prefsFiles = ChromiumPreferencesHelper.EnumerateProfilePreferencesFiles(userDataDir)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (prefsFiles.Count == 0)
            {
                Logger.Warning($"No Chrome Preferences files found under: {userDataDir}");
                return false;
            }

            var updated = 0;
            foreach (var prefs in prefsFiles)
            {
                if (ChromiumPreferencesHelper.TryUpdatePreferencesFile(prefs, "chrome", config))
                    updated++;
            }

            Logger.Info($"Chrome JSON Preferences updated in {updated}/{prefsFiles.Count} profile(s)");
            return updated > 0;
        }
        catch (Exception ex)
        {
            Logger.Error("Chrome JSON file method failed", ex);
            return false;
        }
    }
}

