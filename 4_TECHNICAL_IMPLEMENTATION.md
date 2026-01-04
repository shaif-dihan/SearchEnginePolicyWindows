# Technical Implementation Guide

## Browser Configuration File Locations

### Google Chrome
```
Profile Path: %LOCALAPPDATA%\Google\Chrome\User Data\Default
Preferences File: %LOCALAPPDATA%\Google\Chrome\User Data\Default\Preferences
Registry: HKEY_CURRENT_USER\Software\Google\Chrome\PreferenceMACs
```

### Microsoft Edge
```
Profile Path: %LOCALAPPDATA%\Microsoft\Edge\User Data\Default
Preferences File: %LOCALAPPDATA%\Microsoft\Edge\User Data\Default\Preferences
Registry: HKEY_CURRENT_USER\Software\Microsoft\Edge\PreferenceMACs
```

### Mozilla Firefox
```
Profiles.ini: %APPDATA%\Mozilla\Firefox\profiles.ini
Profile Directory: %APPDATA%\Mozilla\Firefox\Profiles\<profile-id>
Prefs File: %APPDATA%\Mozilla\Firefox\Profiles\<profile-id>\prefs.js
Search Engines: %APPDATA%\Mozilla\Firefox\Profiles\<profile-id>\search.json.mozlz4
```

## Implementation Approach

### Step 1: Check if Browsers are Running

```csharp
public static bool IsBrowserRunning(string browserName)
{
    Process[] processes = Process.GetProcessesByName(browserName);
    return processes.Length > 0;
}

// Usage:
bool chromeRunning = IsBrowserRunning("chrome");
bool edgeRunning = IsBrowserRunning("msedge");
bool firefoxRunning = IsBrowserRunning("firefox");
```

### Step 2: Close Browsers (with user consent)

```csharp
public static void CloseBrowser(string processName, bool force = false)
{
    Process[] processes = Process.GetProcessesByName(processName);
    foreach (Process process in processes)
    {
        if (force)
            process.Kill();
        else
            process.CloseMainWindow();
    }
}
```

### Step 3: Chrome/Edge Configuration

**JSON Structure:**
```json
{
  "default_search_provider_data": {
    "template_url_data": {
      "short_name": "Yahoo",
      "keyword": "yahoo.com",
      "url": "https://search.yahoo.com/search?p={searchTerms}",
      "suggestions_url": "https://search.yahoo.com/sugg/ie?output=fxjson&command={searchTerms}",
      "favicon_url": "https://search.yahoo.com/favicon.ico",
      "safe_for_autoreplace": true,
      "input_encodings": ["UTF-8"]
    }
  },
  "default_search_provider": "yahoo.com"
}
```

**C# Implementation:**
```csharp
public static void ConfigureChromeSearchEngine(string domain, string searchUrl)
{
    string preferencesPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        @"Google\Chrome\User Data\Default\Preferences"
    );
    
    if (!File.Exists(preferencesPath))
        return;
    
    string json = File.ReadAllText(preferencesPath);
    dynamic preferences = JsonConvert.DeserializeObject(json);
    
    // Modify search engine settings
    preferences.default_search_provider_data = new {
        template_url_data = new {
            short_name = "Yahoo",
            keyword = domain,
            url = searchUrl,
            suggestions_url = $"https://{domain}/sugg/ie?output=fxjson&command={{searchTerms}}",
            favicon_url = $"https://{domain}/favicon.ico",
            safe_for_autoreplace = true,
            input_encodings = new[] { "UTF-8" }
        }
    };
    preferences.default_search_provider = domain;
    
    // Write back
    string updatedJson = JsonConvert.SerializeObject(preferences, Formatting.Indented);
    File.WriteAllText(preferencesPath, updatedJson);
}
```

### Step 4: Firefox Configuration

**Prefs.js Format:**
```javascript
user_pref("browser.search.defaultenginename", "yahoo");
user_pref("browser.search.selectedEngine", "yahoo");
```

**C# Implementation:**
```csharp
public static void ConfigureFirefoxSearchEngine(string domain)
{
    string profilesIniPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        @"Mozilla\Firefox\profiles.ini"
    );
    
    if (!File.Exists(profilesIniPath))
        return;
    
    // Parse profiles.ini to find default profile
    string defaultProfile = GetDefaultFirefoxProfile(profilesIniPath);
    if (string.IsNullOrEmpty(defaultProfile))
        return;
    
    string prefsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        @"Mozilla\Firefox\Profiles",
        defaultProfile,
        "prefs.js"
    );
    
    if (!File.Exists(prefsPath))
        return;
    
    // Read existing prefs
    List<string> prefs = File.ReadAllLines(prefsPath).ToList();
    
    // Remove existing search engine prefs
    prefs.RemoveAll(line => line.Contains("browser.search.defaultenginename") || 
                           line.Contains("browser.search.selectedEngine"));
    
    // Add new prefs
    prefs.Add($"user_pref(\"browser.search.defaultenginename\", \"{domain}\");");
    prefs.Add($"user_pref(\"browser.search.selectedEngine\", \"{domain}\");");
    
    // Write back
    File.WriteAllLines(prefsPath, prefs);
}

private static string GetDefaultFirefoxProfile(string profilesIniPath)
{
    // Parse profiles.ini to find default profile
    // Implementation needed
    return null;
}
```

## UAC Elevation Manifest

**app.manifest:**
```xml
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0">
  <trustInfo xmlns="urn:schemas-microsoft-com:asm.v3">
    <security>
      <requestedPrivileges>
        <requestedExecutionLevel level="requireAdministrator" uiAccess="false" />
      </requestedPrivileges>
    </security>
  </trustInfo>
</assembly>
```

## Project Configuration

**SearchEngineChanger.csproj:**
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net6.0-windows</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <ApplicationManifest>app.manifest</ApplicationManifest>
    <PublishSingleFile>true</PublishSingleFile>
    <SelfContained>true</SelfContained>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
  </ItemGroup>
</Project>
```

## Main Program Structure

```csharp
using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace SearchEngineChanger
{
    class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // Check for admin privileges
            if (!IsAdministrator())
            {
                MessageBox.Show("This application requires administrator privileges.", 
                    "Elevation Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // Domain to configure (can be passed as argument or hardcoded)
            string domain = args.Length > 0 ? args[0] : "search.yahoo.com";
            string searchUrl = $"https://{domain}/search?p={{searchTerms}}";
            
            // Check and close browsers
            bool chromeRunning = IsBrowserRunning("chrome");
            bool edgeRunning = IsBrowserRunning("msedge");
            bool firefoxRunning = IsBrowserRunning("firefox");
            
            if (chromeRunning || edgeRunning || firefoxRunning)
            {
                DialogResult result = MessageBox.Show(
                    "Browsers must be closed to modify settings. Close them now?",
                    "Close Browsers",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );
                
                if (result == DialogResult.Yes)
                {
                    if (chromeRunning) CloseBrowser("chrome");
                    if (edgeRunning) CloseBrowser("msedge");
                    if (firefoxRunning) CloseBrowser("firefox");
                    
                    // Wait for browsers to close
                    System.Threading.Thread.Sleep(2000);
                }
            }
            
            // Configure browsers
            try
            {
                ConfigureChromeSearchEngine(domain, searchUrl);
                ConfigureEdgeSearchEngine(domain, searchUrl);
                ConfigureFirefoxSearchEngine(domain);
                
                MessageBox.Show("Search engine configured successfully!", 
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        static bool IsAdministrator()
        {
            System.Security.Principal.WindowsIdentity identity = 
                System.Security.Principal.WindowsIdentity.GetCurrent();
            System.Security.Principal.WindowsPrincipal principal = 
                new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
    }
}
```

## Testing Checklist

- [ ] Test on Windows 10
- [ ] Test on Windows 11
- [ ] Test with Chrome only installed
- [ ] Test with Edge only installed
- [ ] Test with Firefox only installed
- [ ] Test with all browsers installed
- [ ] Test with browsers running
- [ ] Test with browsers closed
- [ ] Test with no browsers installed
- [ ] Test with multiple Chrome profiles
- [ ] Test with multiple Firefox profiles
- [ ] Verify changes persist after browser restart
- [ ] Test with antivirus enabled
- [ ] Test UAC elevation denial

