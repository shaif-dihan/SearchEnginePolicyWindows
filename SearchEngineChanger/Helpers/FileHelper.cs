namespace SearchEngineChanger.Helpers;

/// <summary>
/// File operations utilities with backup support
/// </summary>
public static class FileHelper
{
    /// <summary>
    /// Safely read all text from a file
    /// </summary>
    public static string? ReadAllText(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                return File.ReadAllText(filePath);
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to read file: {filePath}", ex);
        }
        return null;
    }

    /// <summary>
    /// Safely write all text to a file
    /// </summary>
    public static bool WriteAllText(string filePath, string contents)
    {
        try
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            
            File.WriteAllText(filePath, contents);
            Logger.Info($"File written: {filePath}");
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to write file: {filePath}", ex);
            return false;
        }
    }

    /// <summary>
    /// Safely read all lines from a file
    /// </summary>
    public static List<string>? ReadAllLines(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                return File.ReadAllLines(filePath).ToList();
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to read lines from file: {filePath}", ex);
        }
        return null;
    }

    /// <summary>
    /// Safely write all lines to a file
    /// </summary>
    public static bool WriteAllLines(string filePath, IEnumerable<string> lines)
    {
        try
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            
            File.WriteAllLines(filePath, lines);
            Logger.Info($"File written: {filePath}");
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to write lines to file: {filePath}", ex);
            return false;
        }
    }

    /// <summary>
    /// Check if a file exists
    /// </summary>
    public static bool FileExists(string filePath)
    {
        return File.Exists(filePath);
    }

    /// <summary>
    /// Check if a directory exists
    /// </summary>
    public static bool DirectoryExists(string directoryPath)
    {
        return Directory.Exists(directoryPath);
    }
}

