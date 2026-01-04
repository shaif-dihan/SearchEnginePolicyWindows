using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SearchEngineChanger.Helpers;

/// <summary>
/// Backup and restore functionality for browser settings.
/// Produces a single "backup-YYYYMMDD_HHMMSS.json" per run that is restorable.
/// </summary>
public static class BackupHelper
{
    private static readonly object Gate = new();

    private static readonly string BackupRootDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SearchEngineChanger", "backups");

    private static BackupSession? _session;
    private static string? _sessionPath;

    public static void StartSession()
    {
        lock (Gate)
        {
            if (_session != null)
                return;

            Directory.CreateDirectory(BackupRootDir);
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            _sessionPath = Path.Combine(BackupRootDir, $"backup-{timestamp}.json");
            _session = new BackupSession
            {
                TimestampUtc = DateTime.UtcNow,
                Files = new List<FileBackup>(),
                Registry = new List<RegistryValueBackup>()
            };

            Persist();
            Logger.Info($"Backup session started: {_sessionPath}");
        }
    }

    private static void EnsureSession()
    {
        if (_session == null)
            StartSession();
    }

    private static void Persist()
    {
        if (_session == null || string.IsNullOrEmpty(_sessionPath))
            return;

        var json = JsonSerializer.Serialize(_session, new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        });
        File.WriteAllText(_sessionPath, json);
    }

    /// <summary>
    /// Backup a specific set of registry values (by name) so restore can revert them.
    /// Captures whether each value existed, its kind, and its prior value (per registry view).
    /// </summary>
    public static void BackupRegistryValues(RegistryHive hive, string subKey, IEnumerable<string> valueNames)
    {
        try
        {
            EnsureSession();
            if (_session == null)
                return;

            _session.Registry ??= new List<RegistryValueBackup>();

            var names = valueNames.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (names.Length == 0)
                return;

            var views = Environment.Is64BitOperatingSystem
                ? new[] { RegistryView.Registry64, RegistryView.Registry32 }
                : new[] { RegistryView.Registry32 };

            lock (Gate)
            {
                foreach (var view in views)
                {
                    using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                    using var key = baseKey.OpenSubKey(subKey, false);

                    foreach (var name in names)
                    {
                        var existed = false;
                        string? kind = null;
                        object? value = null;

                        if (key != null)
                        {
                            existed = key.GetValueNames().Contains(name, StringComparer.OrdinalIgnoreCase);
                            if (existed)
                            {
                                value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                                kind = key.GetValueKind(name).ToString();
                            }
                        }

                        // Avoid duplicating the same entry if it was already backed up earlier in this session.
                        if (_session.Registry.Any(r =>
                                r.Hive == hive.ToString() &&
                                r.View == view.ToString() &&
                                string.Equals(r.SubKey, subKey, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)))
                        {
                            continue;
                        }

                        _session.Registry.Add(new RegistryValueBackup
                        {
                            Hive = hive.ToString(),
                            View = view.ToString(),
                            SubKey = subKey,
                            Name = name,
                            Existed = existed,
                            Kind = kind,
                            Value = value
                        });
                    }
                }

                Persist();
            }

            Logger.Info($"Registry values backed up: {hive}\\{subKey} ({names.Length} names)");
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to backup registry values: {hive}\\{subKey}", ex);
        }
    }

    /// <summary>
    /// Backup a file to the current backup session (copies file content and records mapping).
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

            EnsureSession();
            if (_session == null || string.IsNullOrEmpty(_sessionPath))
                return;

            lock (Gate)
            {
                _session.Files ??= new List<FileBackup>();

                // Avoid duplicating backups of the same original within a session.
                if (_session.Files.Any(f => string.Equals(f.OriginalPath, filePath, StringComparison.OrdinalIgnoreCase)))
                    return;

                var sessionDir = Path.Combine(BackupRootDir, Path.GetFileNameWithoutExtension(_sessionPath));
                var filesDir = Path.Combine(sessionDir, "files");
                Directory.CreateDirectory(filesDir);

                var safeName = $"{Path.GetFileName(filePath)}.{Guid.NewGuid():N}.bak";
                var backupPath = Path.Combine(filesDir, safeName);

                File.Copy(filePath, backupPath, true);
                _session.Files.Add(new FileBackup { OriginalPath = filePath, BackupPath = backupPath });
                Persist();

                Logger.Info($"File backup created: {backupPath} (from {filePath})");
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to backup file: {filePath}", ex);
        }
    }

    /// <summary>
    /// Restore from the most recent backup session file.
    /// </summary>
    public static void Restore()
    {
        try
        {
            if (!Directory.Exists(BackupRootDir))
            {
                Logger.Warning("No backup directory found");
                MessageBox.Show("No backups found.", "Restore", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var backupFiles = Directory.GetFiles(BackupRootDir, "backup-*.json");
            if (backupFiles.Length == 0)
            {
                Logger.Warning("No backup files found");
                MessageBox.Show("No backups found.", "Restore", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var latestBackup = backupFiles.OrderByDescending(File.GetLastWriteTimeUtc).First();
            Logger.Info($"Restoring from backup: {latestBackup}");

            var sessionJson = File.ReadAllText(latestBackup);
            var session = JsonSerializer.Deserialize<BackupSession>(sessionJson);
            if (session == null)
            {
                MessageBox.Show("Backup file could not be read.", "Restore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var fileRestored = 0;
            var regRestored = 0;
            var regDeleted = 0;

            // Restore files
            foreach (var f in session.Files ?? new List<FileBackup>())
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(f.OriginalPath) || string.IsNullOrWhiteSpace(f.BackupPath))
                        continue;
                    if (!File.Exists(f.BackupPath))
                        continue;

                    var dir = Path.GetDirectoryName(f.OriginalPath);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);

                    File.Copy(f.BackupPath, f.OriginalPath, true);
                    fileRestored++;
                }
                catch (Exception ex)
                {
                    Logger.Error($"Failed to restore file: {f.OriginalPath}", ex);
                }
            }

            // Restore registry values
            foreach (var r in session.Registry ?? new List<RegistryValueBackup>())
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(r.Hive) ||
                        string.IsNullOrWhiteSpace(r.View) ||
                        string.IsNullOrWhiteSpace(r.SubKey) ||
                        string.IsNullOrWhiteSpace(r.Name))
                    {
                        continue;
                    }

                    if (!Enum.TryParse<RegistryHive>(r.Hive, out var hive))
                        continue;
                    if (!Enum.TryParse<RegistryView>(r.View, out var view))
                        continue;

                    using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                    using var key = baseKey.CreateSubKey(r.SubKey, true);
                    if (key == null)
                        continue;

                    if (!r.Existed)
                    {
                        key.DeleteValue(r.Name, false);
                        regDeleted++;
                        continue;
                    }

                    var kind = RegistryValueKind.String;
                    if (!string.IsNullOrEmpty(r.Kind) && Enum.TryParse<RegistryValueKind>(r.Kind, out var parsedKind))
                        kind = parsedKind;

                    // RegistryKey.SetValue handles null poorly; treat null as delete.
                    if (r.Value == null)
                    {
                        key.DeleteValue(r.Name, false);
                        regDeleted++;
                    }
                    else
                    {
                        key.SetValue(r.Name, r.Value, kind);
                        regRestored++;
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error($"Failed to restore registry value: {r.Hive}\\{r.SubKey}\\{r.Name}", ex);
                }
            }

            MessageBox.Show(
                "Restore complete.\n\n" +
                $"Files restored: {fileRestored}\n" +
                $"Registry values restored: {regRestored}\n" +
                $"Registry values deleted: {regDeleted}\n\n" +
                "Please restart your browsers.",
                "Restore",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to restore from backup", ex);
            MessageBox.Show($"Restore failed: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private sealed class BackupSession
    {
        public DateTime TimestampUtc { get; set; }
        public List<FileBackup>? Files { get; set; }
        public List<RegistryValueBackup>? Registry { get; set; }
    }

    private sealed class FileBackup
    {
        public string? OriginalPath { get; set; }
        public string? BackupPath { get; set; }
    }

    private sealed class RegistryValueBackup
    {
        public string? Hive { get; set; }
        public string? View { get; set; }
        public string? SubKey { get; set; }
        public string? Name { get; set; }
        public bool Existed { get; set; }
        public string? Kind { get; set; }
        public object? Value { get; set; }
    }
}



