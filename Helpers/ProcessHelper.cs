using System.Diagnostics;

namespace SearchEngineChanger.Helpers;

/// <summary>
/// Browser process detection and management utilities
/// </summary>
public static class ProcessHelper
{
    /// <summary>
    /// Check if a browser process is running
    /// </summary>
    public static bool IsBrowserRunning(string processName)
    {
        try
        {
            Process[] processes = Process.GetProcessesByName(processName);
            return processes.Length > 0;
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to check if {processName} is running", ex);
            return false;
        }
    }

    /// <summary>
    /// Close a browser process gracefully or forcefully
    /// </summary>
    public static void CloseBrowser(string processName, bool force = false)
    {
        try
        {
            Process[] processes = Process.GetProcessesByName(processName);
            foreach (Process process in processes)
            {
                try
                {
                    if (force)
                    {
                        process.Kill();
                        Logger.Info($"Forcefully closed {processName} (PID: {process.Id})");
                    }
                    else
                    {
                        process.CloseMainWindow();
                        Logger.Info($"Sent close signal to {processName} (PID: {process.Id})");
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error($"Failed to close process {processName} (PID: {process.Id})", ex);
                }
                finally
                {
                    process.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to close browser {processName}", ex);
        }
    }

    /// <summary>
    /// Wait for a browser process to close, with timeout
    /// </summary>
    public static void WaitForBrowserClose(string processName, int timeoutSeconds = 10)
    {
        int elapsed = 0;
        while (IsBrowserRunning(processName) && elapsed < timeoutSeconds)
        {
            System.Threading.Thread.Sleep(1000);
            elapsed++;
        }

        if (IsBrowserRunning(processName))
        {
            Logger.Warning($"{processName} did not close within {timeoutSeconds} seconds");
        }
        else
        {
            Logger.Info($"{processName} closed successfully");
        }
    }

    /// <summary>
    /// Detect all running browsers
    /// </summary>
    public static List<string> DetectRunningBrowsers()
    {
        var runningBrowsers = new List<string>();
        
        var browsers = new[] { "chrome", "msedge", "firefox" };
        foreach (var browser in browsers)
        {
            if (IsBrowserRunning(browser))
            {
                runningBrowsers.Add(browser);
            }
        }
        
        return runningBrowsers;
    }
}

