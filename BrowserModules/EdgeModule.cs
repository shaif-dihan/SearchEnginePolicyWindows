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
    private const string EdgeUserDataPath = @"Microsoft\Edge\User Data";

    private static readonly string[] PolicyValueNames =
    {
        "DefaultSearchProviderEnabled",
        "DefaultSearchProviderName",
        "DefaultSearchProviderKeyword",
        "DefaultSearchProviderSearchURL",
        "DefaultSearchProviderSuggestURL"
    };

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

        var policySuccess = TryPolicyMethod(config);
        var jsonSuccess = TryJsonFileMethod(config);

        if (policySuccess || jsonSuccess)
        {
            Logger.Info($"Edge configured - Policy: {policySuccess}, JSON: {jsonSuccess}");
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
        var currentUserSuccess = false;
        var localMachineSuccess = false;

        // HKCU
        try
        {
            BackupHelper.BackupRegistryValues(RegistryHive.CurrentUser, EdgePolicyPath, PolicyValueNames);

            RegistryHelper.WriteDword(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderEnabled", 1);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderName", config.DisplayName);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderKeyword", config.Keyword);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderSearchURL", config.SearchUrl);
            RegistryHelper.WriteString(RegistryHive.CurrentUser, EdgePolicyPath, "DefaultSearchProviderSuggestURL", config.SuggestUrl);

            currentUserSuccess = true;
            Logger.Info("Edge policies written to HKEY_CURRENT_USER");
        }
        catch (Exception ex)
        {
            Logger.Error("Edge policy method (CurrentUser) failed", ex);
        }

        // HKLM (often more respected)
        try
        {
            BackupHelper.BackupRegistryValues(RegistryHive.LocalMachine, EdgePolicyPath, PolicyValueNames);

            RegistryHelper.WriteDword(RegistryHive.LocalMachine, EdgePolicyPath, "DefaultSearchProviderEnabled", 1);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, EdgePolicyPath, "DefaultSearchProviderName", config.DisplayName);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, EdgePolicyPath, "DefaultSearchProviderKeyword", config.Keyword);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, EdgePolicyPath, "DefaultSearchProviderSearchURL", config.SearchUrl);
            RegistryHelper.WriteString(RegistryHive.LocalMachine, EdgePolicyPath, "DefaultSearchProviderSuggestURL", config.SuggestUrl);

            localMachineSuccess = true;
            Logger.Info("Edge policies written to HKEY_LOCAL_MACHINE");
        }
        catch (Exception ex)
        {
            Logger.Error("Edge policy method (LocalMachine) failed", ex);
        }

        return currentUserSuccess || localMachineSuccess;
    }

    /// <summary>
    /// Fallback method: Configure via JSON Preferences file
    /// </summary>
    private static bool TryJsonFileMethod(SearchEngineConfig config)
    {
        try
        {
            var userDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                EdgeUserDataPath
            );

            var prefsFiles = ChromiumPreferencesHelper.EnumerateProfilePreferencesFiles(userDataDir)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (prefsFiles.Count == 0)
            {
                Logger.Warning($"No Edge Preferences files found under: {userDataDir}");
                return false;
            }

            var updated = 0;
            foreach (var prefs in prefsFiles)
            {
                if (ChromiumPreferencesHelper.TryUpdatePreferencesFile(prefs, "msedge", config))
                    updated++;
            }

            Logger.Info($"Edge JSON Preferences updated in {updated}/{prefsFiles.Count} profile(s)");
            return updated > 0;
        }
        catch (Exception ex)
        {
            Logger.Error("Edge JSON file method failed", ex);
            return false;
        }
    }
}

