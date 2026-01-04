using System.Diagnostics;

namespace SearchEngineChanger.Helpers;

/// <summary>
/// Dual logging utility - writes to both file and Windows Event Log
/// </summary>
public static class Logger
{
    private static readonly string LogDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                     "SearchEngineChanger");
    private static readonly string FilePath = Path.Combine(LogDir, "installer.log");
    private const string EventLogSource = "SearchEngineChanger";
    private const string EventLogName = "Application";

    static Logger()
    {
        try
        {
            Directory.CreateDirectory(LogDir);
            
            // Create Event Log source if it doesn't exist
            if (!EventLog.SourceExists(EventLogSource))
            {
                EventLog.CreateEventSource(EventLogSource, EventLogName);
            }
        }
        catch (Exception ex)
        {
            // If we can't create Event Log source, continue with file logging only
            try
            {
                File.AppendAllText(FilePath, $"[WARN] {DateTime.Now:u} Failed to create Event Log source: {ex.Message}\n");
            }
            catch { }
        }
    }

    /// <summary>
    /// Log an informational message
    /// </summary>
    public static void Info(string message)
    {
        try
        {
            var logMessage = $"[I] {DateTime.Now:u} {message}\n";
            File.AppendAllText(FilePath, logMessage);
            
            if (EventLog.SourceExists(EventLogSource))
            {
                EventLog.WriteEntry(EventLogSource, message, EventLogEntryType.Information);
            }
        }
        catch
        {
            // Silently fail if logging is not possible
        }
    }

    /// <summary>
    /// Log an error message with exception details
    /// </summary>
    public static void Error(string message, Exception? ex = null)
    {
        try
        {
            var errorMessage = ex != null 
                ? $"[E] {DateTime.Now:u} {message}: {ex.GetType().Name} - {ex.Message}\nStack Trace: {ex.StackTrace}\n"
                : $"[E] {DateTime.Now:u} {message}\n";
            
            File.AppendAllText(FilePath, errorMessage);
            
            if (EventLog.SourceExists(EventLogSource))
            {
                var eventMessage = ex != null 
                    ? $"{message}: {ex.GetType().Name} - {ex.Message}"
                    : message;
                EventLog.WriteEntry(EventLogSource, eventMessage, EventLogEntryType.Error);
            }
        }
        catch
        {
            // Silently fail if logging is not possible
        }
    }

    /// <summary>
    /// Log a warning message
    /// </summary>
    public static void Warning(string message)
    {
        try
        {
            var logMessage = $"[W] {DateTime.Now:u} {message}\n";
            File.AppendAllText(FilePath, logMessage);
            
            if (EventLog.SourceExists(EventLogSource))
            {
                EventLog.WriteEntry(EventLogSource, message, EventLogEntryType.Warning);
            }
        }
        catch
        {
            // Silently fail if logging is not possible
        }
    }
}

