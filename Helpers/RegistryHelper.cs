using Microsoft.Win32;

namespace SearchEngineChanger.Helpers;

/// <summary>
/// Registry read/write utilities with 64-bit registry view support
/// </summary>
public static class RegistryHelper
{
    private static readonly RegistryView PreferredView =
        Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Registry32;

    private static IEnumerable<RegistryView> ViewsToWrite()
    {
        // On 64-bit Windows, some apps read policy values from the 32-bit view.
        // Writing both increases compatibility (especially if a 32-bit browser is installed).
        if (Environment.Is64BitOperatingSystem)
        {
            yield return RegistryView.Registry64;
            yield return RegistryView.Registry32;
        }
        else
        {
            yield return RegistryView.Registry32;
        }
    }

    /// <summary>
    /// Write a string value to the registry
    /// </summary>
    public static void WriteString(RegistryHive hive, string subKey, string name, string value)
    {
        try
        {
            foreach (var view in ViewsToWrite())
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var key = baseKey.CreateSubKey(subKey, true);
                if (key != null)
                {
                    key.SetValue(name, value, RegistryValueKind.String);
                    Logger.Info($"Registry write ({view}): {hive}\\{subKey}\\{name} = {value}");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to write registry string: {hive}\\{subKey}\\{name}", ex);
            throw;
        }
    }

    /// <summary>
    /// Write a DWORD value to the registry
    /// </summary>
    public static void WriteDword(RegistryHive hive, string subKey, string name, int value)
    {
        try
        {
            foreach (var view in ViewsToWrite())
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var key = baseKey.CreateSubKey(subKey, true);
                if (key != null)
                {
                    key.SetValue(name, value, RegistryValueKind.DWord);
                    Logger.Info($"Registry write ({view}): {hive}\\{subKey}\\{name} = {value}");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to write registry DWORD: {hive}\\{subKey}\\{name}", ex);
            throw;
        }
    }

    /// <summary>
    /// Read a string value from the registry
    /// </summary>
    public static string? ReadString(RegistryHive hive, string subKey, string name)
    {
        try
        {
            // Prefer native view first, then try the other view on 64-bit OS.
            var views = Environment.Is64BitOperatingSystem
                ? new[] { PreferredView, PreferredView == RegistryView.Registry64 ? RegistryView.Registry32 : RegistryView.Registry64 }
                : new[] { RegistryView.Registry32 };

            foreach (var view in views)
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var key = baseKey.OpenSubKey(subKey, false);
                if (key != null)
                {
                    var v = key.GetValue(name) as string;
                    if (!string.IsNullOrEmpty(v))
                        return v;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to read registry string: {hive}\\{subKey}\\{name}", ex);
        }
        return null;
    }

    /// <summary>
    /// Read a DWORD value from the registry
    /// </summary>
    public static int? ReadDword(RegistryHive hive, string subKey, string name)
    {
        try
        {
            var views = Environment.Is64BitOperatingSystem
                ? new[] { PreferredView, PreferredView == RegistryView.Registry64 ? RegistryView.Registry32 : RegistryView.Registry64 }
                : new[] { RegistryView.Registry32 };

            foreach (var view in views)
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var key = baseKey.OpenSubKey(subKey, false);
                if (key != null)
                {
                    var value = key.GetValue(name);
                    if (value is int intValue)
                        return intValue;
                    if (value != null)
                        return Convert.ToInt32(value);
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to read registry DWORD: {hive}\\{subKey}\\{name}", ex);
        }
        return null;
    }

    /// <summary>
    /// Check if a registry key exists
    /// </summary>
    public static bool KeyExists(RegistryHive hive, string subKey)
    {
        try
        {
            var views = Environment.Is64BitOperatingSystem
                ? new[] { PreferredView, PreferredView == RegistryView.Registry64 ? RegistryView.Registry32 : RegistryView.Registry64 }
                : new[] { RegistryView.Registry32 };

            foreach (var view in views)
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var key = baseKey.OpenSubKey(subKey, false);
                if (key != null)
                    return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Delete a registry value
    /// </summary>
    public static void DeleteValue(RegistryHive hive, string subKey, string name)
    {
        try
        {
            foreach (var view in ViewsToWrite())
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var key = baseKey.OpenSubKey(subKey, true);
                if (key != null)
                {
                    key.DeleteValue(name, false);
                    Logger.Info($"Registry delete ({view}): {hive}\\{subKey}\\{name}");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to delete registry value: {hive}\\{subKey}\\{name}", ex);
        }
    }
}

