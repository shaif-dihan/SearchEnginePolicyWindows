using Microsoft.Win32;

namespace SearchEngineChanger.Helpers;

/// <summary>
/// Registry read/write utilities with 64-bit registry view support
/// </summary>
public static class RegistryHelper
{
    /// <summary>
    /// Write a string value to the registry
    /// </summary>
    public static void WriteString(RegistryHive hive, string subKey, string name, string value)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.CreateSubKey(subKey, true);
            if (key != null)
            {
                key.SetValue(name, value, RegistryValueKind.String);
                Logger.Info($"Registry write: {hive}\\{subKey}\\{name} = {value}");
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
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.CreateSubKey(subKey, true);
            if (key != null)
            {
                key.SetValue(name, value, RegistryValueKind.DWord);
                Logger.Info($"Registry write: {hive}\\{subKey}\\{name} = {value}");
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
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(subKey, false);
            if (key != null)
            {
                return key.GetValue(name) as string;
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
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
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
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(subKey, false);
            return key != null;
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
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(subKey, true);
            if (key != null)
            {
                key.DeleteValue(name, false);
                Logger.Info($"Registry delete: {hive}\\{subKey}\\{name}");
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to delete registry value: {hive}\\{subKey}\\{name}", ex);
        }
    }
}

