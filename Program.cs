using System.Security.Principal;
using System.Windows.Forms;
using SearchEngineChanger.BrowserModules;
using SearchEngineChanger.Helpers;
using SearchEngineChanger.Models;

namespace SearchEngineChanger;

/// <summary>
/// Main entry point for Windows Search Engine Changer
/// </summary>
static class Program
{
    /// <summary>
    /// The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // Check for restore mode
        if (args.Length > 0 && args[0] == "--restore")
        {
            BackupHelper.Restore();
            return;
        }

        // Verify administrator privileges
        if (!IsAdministrator())
        {
            MessageBox.Show(
                "This application requires administrator privileges.\n\n" +
                "Please right-click and select 'Run as administrator'.",
                "Elevation Required",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
            return;
        }

        // Initialize logger
        Logger.Info("Search Engine Changer started");

        // Initialize backup session for this run (used by all modules)
        BackupHelper.StartSession();

        // Create search engine configuration
        // Default: search.yahoo.com (can be changed or passed as argument)
        // Note: --restore is handled above; here we treat the first non-flag arg as the domain.
        string? domainArg = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.OrdinalIgnoreCase));
        string domain = string.IsNullOrWhiteSpace(domainArg) ? "search.yahoo.com" : domainArg;
        bool isDefaultDomain = string.Equals(domain, "search.yahoo.com", StringComparison.OrdinalIgnoreCase);
        
        var config = new SearchEngineConfig(
            Domain: domain,
            DisplayName: isDefaultDomain ? "Yahoo" : domain,
            Keyword: isDefaultDomain ? "yahoo.com" : domain,
            SearchUrl: $"https://{domain}/search?p={{searchTerms}}",
            SuggestUrl: $"https://{domain}/sugg/ie?output=fxjson&command={{searchTerms}}",
            IconUrl: $"https://{domain}/favicon.ico"
        );

        Logger.Info($"Configuring search engine for domain: {domain}");

        // Check for running browsers
        var runningBrowsers = ProcessHelper.DetectRunningBrowsers();
        if (runningBrowsers.Count > 0)
        {
            var browserNames = string.Join(", ", runningBrowsers.Select(b => 
                b == "chrome" ? "Chrome" : 
                b == "msedge" ? "Edge" : 
                b == "firefox" ? "Firefox" : b
            ));

            var result = MessageBox.Show(
                $"The following browsers are currently running:\n{browserNames}\n\n" +
                "Browsers must be closed to modify settings.\n\n" +
                "Would you like to close them now?",
                "Close Browsers",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                foreach (var browser in runningBrowsers)
                {
                    Logger.Info($"Closing browser: {browser}");
                    ProcessHelper.CloseBrowser(browser);
                }

                // Wait for browsers to close
                foreach (var browser in runningBrowsers)
                {
                    ProcessHelper.WaitForBrowserClose(browser, timeoutSeconds: 10);
                }

                // Verify all browsers are closed
                var stillRunning = ProcessHelper.DetectRunningBrowsers();
                if (stillRunning.Count > 0)
                {
                    var stillRunningNames = string.Join(", ", stillRunning.Select(b => 
                        b == "chrome" ? "Chrome" : 
                        b == "msedge" ? "Edge" : 
                        b == "firefox" ? "Firefox" : b
                    ));

                    var forceResult = MessageBox.Show(
                        $"The following browsers are still running:\n{stillRunningNames}\n\n" +
                        "Would you like to force close them?",
                        "Force Close Browsers",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning
                    );

                    if (forceResult == DialogResult.Yes)
                    {
                        foreach (var browser in stillRunning)
                        {
                            ProcessHelper.CloseBrowser(browser, force: true);
                            ProcessHelper.WaitForBrowserClose(browser, timeoutSeconds: 5);
                        }
                    }
                    else
                    {
                        MessageBox.Show(
                            "Please close all browsers manually and run this installer again.",
                            "Browsers Must Be Closed",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information
                        );
                        return;
                    }
                }
            }
            else
            {
                MessageBox.Show(
                    "Please close all browsers manually and run this installer again.",
                    "Browsers Must Be Closed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                return;
            }
        }

        // Configure browsers
        var results = new Dictionary<string, bool>();

        // Chrome
        if (ChromeModule.IsInstalled())
        {
            Logger.Info("Chrome is installed, configuring...");
            results["Chrome"] = ChromeModule.Configure(config);
        }
        else
        {
            Logger.Info("Chrome is not installed");
        }

        // Edge
        if (EdgeModule.IsInstalled())
        {
            Logger.Info("Edge is installed, configuring...");
            results["Edge"] = EdgeModule.Configure(config);
        }
        else
        {
            Logger.Info("Edge is not installed");
        }

        // Firefox
        if (FirefoxModule.IsInstalled())
        {
            Logger.Info("Firefox is installed, configuring...");
            results["Firefox"] = FirefoxModule.Configure(config);
        }
        else
        {
            Logger.Info("Firefox is not installed");
        }

        // Show results
        ShowResults(results, config.Domain);

        Logger.Info("Configuration process completed");
    }

    /// <summary>
    /// Check if the current process is running with administrator privileges
    /// </summary>
    static bool IsAdministrator()
    {
        try
        {
            WindowsIdentity identity = WindowsIdentity.GetCurrent();
            WindowsPrincipal principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Display configuration results to the user
    /// </summary>
    static void ShowResults(Dictionary<string, bool> results, string domain)
    {
        if (results.Count == 0)
        {
            MessageBox.Show(
                "No browsers were found installed on this system.\n\n" +
                "This application supports:\n" +
                "- Google Chrome\n" +
                "- Microsoft Edge\n" +
                "- Mozilla Firefox",
                "No Browsers Found",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
            return;
        }

        var message = $"Search engine configuration completed for: {domain}\n\n";
        var successCount = 0;
        var failCount = 0;

        foreach (var result in results)
        {
            var status = result.Value ? "✓ Configured" : "✗ Failed";
            message += $"{result.Key}: {status}\n";
            
            if (result.Value)
                successCount++;
            else
                failCount++;
        }

        message += "\nPlease restart your browsers to see the changes.\n\n";
        message += "Note: To restore original settings, run:\n";
        message += "SearchEngineChanger.exe --restore";

        var icon = successCount > 0 
            ? (failCount > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information)
            : MessageBoxIcon.Error;

        MessageBox.Show(
            message,
            "Configuration Complete",
            MessageBoxButtons.OK,
            icon
        );
    }
}
