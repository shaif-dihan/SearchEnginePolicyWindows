using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SearchEngineChanger.Helpers;

/// <summary>
/// Backup and restore functionality for browser settings
/// </summary>
public static class BackupHelper
{
    private static readonly string BackupDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                     "SearchEngineChanger", "backups");
    
    private static string GetBackupFilePath()
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        return Path.Combine(BackupDir, $"backup-{timestamp}.json");
    }

    /// <summary>
    /// Backup registry keys to JSON
    /// </summary>
    public static void BackupRegistry(RegistryHive hive, string subKey, Dictionary<string, object>? existingValues = null)
    {
        try
        {
            Directory.CreateDirectory(BackupDir);
            var backupPath = GetBackupFilePath();
            
            var backup = new
            {
                Timestamp = DateTime.Now,
                Type = "Registry",
                Hive = hive.ToString(),
                SubKey = subKey,
                Values = existingValues ?? new Dictionary<string, object>()
            };

            // Read existing values if not provided
            if (existingValues == null)
            {
                try
                {
                    using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
                    using var key = baseKey.OpenSubKey(subKey, false);
                    if (key != null)
                    {
                        var values = new Dictionary<string, object>();
                        foreach (var valueName in key.GetValueNames())
                        {
                            var value = key.GetValue(valueName);
                            if (value != null)
                            {
                                values[valueName] = value;
                            }
                        }
                        backup = new
                        {
                            Timestamp = DateTime.Now,
                            Type = "Registry",
                            Hive = hive.ToString(),
                            SubKey = subKey,
                            Values = values
                        };
                    }
                }
                catch { }
            }

            var json = JsonSerializer.Serialize(backup, new JsonSerializerOptions { WriteIndented = true });
            File.AppendAllText(backupPath, json + Environment.NewLine);
            
            Logger.Info($"Registry backup created: {backupPath}");
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to backup registry: {hive}\\{subKey}", ex);
        }
    }

    /// <summary>
    /// Backup a file with timestamp
    /// </summary>
    public static void BackupFile(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                Logger.Warning($"File does not exist for backup: {filePath}");
                return;
            }

            Directory.CreateDirectory(BackupDir);
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var fileName = Path.GetFileName(filePath);
            var backupPath = Path.Combine(BackupDir, $"{fileName}.{timestamp}.bak");

            File.Copy(filePath, backupPath, true);
            
            Logger.Info($"File backup created: {backupPath}");
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to backup file: {filePath}", ex);
        }
    }

    /// <summary>
    /// Backup a directory
    /// </summary>
    public static void BackupDirectory(string directoryPath)
    {
        try
        {
            if (!Directory.Exists(directoryPath))
            {
                Logger.Warning($"Directory does not exist for backup: {directoryPath}");
                return;
            }

            Directory.CreateDirectory(BackupDir);
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var dirName = new DirectoryInfo(directoryPath).Name;
            var backupPath = Path.Combine(BackupDir, $"{dirName}.{timestamp}");

            // Copy directory recursively
            CopyDirectory(directoryPath, backupPath);
            
            Logger.Info($"Directory backup created: {backupPath}");
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to backup directory: {directoryPath}", ex);
        }
    }

    private static void CopyDirectory(string sourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);

        foreach (var file in Directory.GetFiles(sourceDir))
        {
            var fileName = Path.GetFileName(file);
            var destFile = Path.Combine(destDir, fileName);
            File.Copy(file, destFile, true);
        }

        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            var dirName = Path.GetFileName(dir);
            var destSubDir = Path.Combine(destDir, dirName);
            CopyDirectory(dir, destSubDir);
        }
    }

    /// <summary>
    /// Restore from backups (simplified - would need full implementation based on backup format)
    /// </summary>
    public static void Restore()
    {
        try
        {
            if (!Directory.Exists(BackupDir))
            {
                Logger.Warning("No backup directory found");
                return;
            }

            var backupFiles = Directory.GetFiles(BackupDir, "*.json");
            if (backupFiles.Length == 0)
            {
                Logger.Warning("No backup files found");
                return;
            }

            // Get the most recent backup
            var latestBackup = backupFiles.OrderByDescending(f => File.GetCreationTime(f)).First();
            
            Logger.Info($"Restoring from backup: {latestBackup}");
            // Full restore implementation would parse JSON and restore registry/files
            // This is a placeholder - full implementation would be more complex
            
            MessageBox.Show(
                "Restore functionality is available.\n" +
                $"Latest backup: {Path.GetFileName(latestBackup)}\n\n" +
                "Note: Full restore implementation would parse backup files and restore original settings.",
                "Restore",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to restore from backup", ex);
            MessageBox.Show(
                $"Restore failed: {ex.Message}",
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
    }
}

