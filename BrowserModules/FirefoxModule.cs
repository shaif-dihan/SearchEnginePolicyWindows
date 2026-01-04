using System.Text.Json;
using Microsoft.Win32;
using SearchEngineChanger.Helpers;
using SearchEngineChanger.Models;

namespace SearchEngineChanger.BrowserModules;

/// <summary>
/// Mozilla Firefox browser configuration module with hybrid approach:
/// Primary: Distribution policies.json
/// Fallback: prefs.js file modification
/// </summary>
public static class FirefoxModule
{
    private const string FirefoxProfilesIniPath = @"Mozilla\Firefox\profiles.ini";
    private const string FirefoxProfilesPath = @"Mozilla\Firefox\Profiles";
    private const string FirefoxAppPathsSubKey = @"Software\Microsoft\Windows\CurrentVersion\App Paths\firefox.exe";

    /// <summary>
    /// Check if Firefox is installed
    /// </summary>
    public static bool IsInstalled()
    {
        if (TryGetFirefoxExePath(out var firefoxExePath) && File.Exists(firefoxExePath))
            return true;

        // Also check for profiles directory
        var profilesPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            FirefoxProfilesPath
        );
        return Directory.Exists(profilesPath);
    }

    /// <summary>
    /// Configure Firefox search engine using hybrid approach
    /// </summary>
    public static bool Configure(SearchEngineConfig config)
    {
        Logger.Info("Starting Firefox configuration...");

        // Try policy method first (primary)
        if (TryPolicyMethod(config))
        {
            Logger.Info("Firefox configured successfully using policy method");
            return true;
        }

        // Fallback to prefs.js method
        if (TryPrefsJsMethod(config))
        {
            Logger.Info("Firefox configured successfully using prefs.js method");
            return true;
        }

        Logger.Error("Firefox configuration failed - both methods failed");
        return false;
    }

    /// <summary>
    /// Primary method: Configure via distribution/policies.json
    /// </summary>
    private static bool TryPolicyMethod(SearchEngineConfig config)
    {
        try
        {
            // Find Firefox installation directory
            if (!TryGetFirefoxExePath(out var firefoxExePath) || !File.Exists(firefoxExePath))
            {
                Logger.Warning("Firefox executable not found in registry");
                return false;
            }

            var firefoxDir = Path.GetDirectoryName(firefoxExePath);
            if (string.IsNullOrEmpty(firefoxDir))
            {
                Logger.Error("Could not determine Firefox installation directory");
                return false;
            }

            var distributionDir = Path.Combine(firefoxDir, "distribution");
            var policiesJsonPath = Path.Combine(distributionDir, "policies.json");

            // Backup existing policies.json (restorable) if it exists
            if (File.Exists(policiesJsonPath))
                BackupHelper.BackupFile(policiesJsonPath);

            // Create distribution directory if it doesn't exist
            Directory.CreateDirectory(distributionDir);

            // Create policies.json
            var policies = new
            {
                policies = new
                {
                    SearchEngines = new
                    {
                        Add = new[]
                        {
                            new
                            {
                                Name = config.DisplayName,
                                Alias = config.Keyword,
                                Description = $"{config.DisplayName} Search",
                                Method = "GET",
                                // Firefox policy schema expects URLTemplate (not TemplateURL)
                                // and supports {searchTerms} placeholder.
                                URLTemplate = config.SearchUrl,
                                SuggestURL = config.SuggestUrl,
                                IconURL = config.IconUrl
                            }
                        },
                        Default = config.DisplayName
                    }
                }
            };

            var json = JsonSerializer.Serialize(policies, new JsonSerializerOptions 
            { 
                WriteIndented = true 
            });

            return FileHelper.WriteAllText(policiesJsonPath, json);
        }
        catch (Exception ex)
        {
            Logger.Error("Firefox policy method failed", ex);
            return false;
        }
    }

    /// <summary>
    /// Fallback method: Configure via prefs.js file
    /// </summary>
    private static bool TryPrefsJsMethod(SearchEngineConfig config)
    {
        try
        {
            var profilesIniPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                FirefoxProfilesIniPath
            );

            if (!File.Exists(profilesIniPath))
            {
                Logger.Warning($"Firefox profiles.ini not found: {profilesIniPath}");
                return false;
            }

            // Find default profile
            var defaultProfile = GetDefaultProfile(profilesIniPath);
            if (string.IsNullOrEmpty(defaultProfile))
            {
                Logger.Error("Could not find default Firefox profile");
                return false;
            }

            var prefsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                FirefoxProfilesPath,
                defaultProfile,
                "prefs.js"
            );

            if (!File.Exists(prefsPath))
            {
                Logger.Warning($"Firefox prefs.js not found: {prefsPath}");
                return false;
            }

            // Backup prefs.js
            BackupHelper.BackupFile(prefsPath);

            // Read existing prefs
            var prefs = FileHelper.ReadAllLines(prefsPath);
            if (prefs == null)
            {
                Logger.Error("Failed to read Firefox prefs.js");
                return false;
            }

            // Remove existing search engine preferences
            prefs = prefs.Where(line => 
                !line.Contains("browser.search.defaultenginename") && 
                !line.Contains("browser.search.selectedEngine")
            ).ToList();

            // Add new preferences
            prefs.Add($"user_pref(\"browser.search.defaultenginename\", \"{config.Keyword}\");");
            prefs.Add($"user_pref(\"browser.search.selectedEngine\", \"{config.Keyword}\");");

            // Write back
            return FileHelper.WriteAllLines(prefsPath, prefs);
        }
        catch (Exception ex)
        {
            Logger.Error("Firefox prefs.js method failed", ex);
            return false;
        }
    }

    /// <summary>
    /// Parse profiles.ini to find the default profile
    /// </summary>
    private static string? GetDefaultProfile(string profilesIniPath)
    {
        try
        {
            var lines = File.ReadAllLines(profilesIniPath);
            string? currentSection = null;
            bool isDefault = false;
            string? path = null;
            bool isRelative = false;

            foreach (var line in lines)
            {
                var trimmedLine = line.Trim();
                
                if (trimmedLine.StartsWith("[") && trimmedLine.EndsWith("]"))
                {
                    currentSection = trimmedLine;
                    isDefault = false;
                    path = null;
                    isRelative = false;
                }
                else if (string.Equals(trimmedLine, "Default=1", StringComparison.OrdinalIgnoreCase))
                {
                    isDefault = true;
                }
                else if (trimmedLine.StartsWith("Path=") && isDefault)
                {
                    path = trimmedLine.Substring(5);
                }
                else if (trimmedLine.StartsWith("IsRelative=") && isDefault)
                {
                    isRelative = trimmedLine.Substring(11) == "1";
                }

                // If we found a default profile with path, return it
                if (isDefault && !string.IsNullOrEmpty(path))
                {
                    if (isRelative)
                    {
                        return path;
                    }
                    else
                    {
                        // Absolute path - extract just the profile folder name
                        return Path.GetFileName(path);
                    }
                }
            }

            // If no default found, try to get the first profile
            foreach (var line in lines)
            {
                if (line.Trim().StartsWith("Path="))
                {
                    var profilePath = line.Trim().Substring(5);
                    if (!string.IsNullOrEmpty(profilePath))
                    {
                        return Path.GetFileName(profilePath);
                    }
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to parse Firefox profiles.ini", ex);
            return null;
        }
    }

    private static bool TryGetFirefoxExePath(out string firefoxExePath)
    {
        firefoxExePath = string.Empty;
        try
        {
            foreach (var view in Environment.Is64BitOperatingSystem
                         ? new[] { RegistryView.Registry64, RegistryView.Registry32 }
                         : new[] { RegistryView.Registry32 })
            {
                try
                {
                    using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                    using var key = baseKey.OpenSubKey(FirefoxAppPathsSubKey, false);
                    var path = key?.GetValue("") as string;
                    if (!string.IsNullOrEmpty(path))
                    {
                        firefoxExePath = path;
                        return true;
                    }
                }
                catch { }
            }
        }
        catch { }

        return false;
    }
}

