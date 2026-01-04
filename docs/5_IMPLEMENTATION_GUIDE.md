# Step-by-Step Implementation Guide

## Part 1: Building Single EXE (Without Code Signing)

### Prerequisites Setup

#### Step 1: Install Visual Studio 2022
1. Download Visual Studio 2022 Community Edition (free) from: https://visualstudio.microsoft.com/
2. During installation, select:
   - ✅ **.NET desktop development** workload
   - ✅ **.NET 6.0 SDK** or **.NET Framework 4.8 SDK**
   - ✅ **Windows Forms** (if using GUI)
3. Complete installation and restart if required

#### Step 2: Verify Installation
1. Open Command Prompt or PowerShell
2. Run: `dotnet --version`
3. Should display version 6.0.x or higher
4. Run: `dotnet --list-sdks`
5. Verify .NET SDK is installed

---

### Project Creation

#### Step 3: Create New Project
1. Open Visual Studio 2022
2. Click **"Create a new project"**
3. Select **"Console App"** (C#) or **"Windows Forms App"** (C#)
4. Click **Next**
5. Project name: `SearchEngineChanger`
6. Location: Choose your project directory
7. Framework: Select **.NET 6.0** (or .NET Framework 4.8)
8. Click **Create**

#### Step 4: Configure Project for Windows EXE
1. Right-click project in Solution Explorer → **Properties**
2. Go to **Application** tab:
   - **Output type**: `Windows Application` (not Console Application)
   - **Target framework**: `.NET 6.0` (or .NET Framework 4.8)
3. Go to **Build** tab:
   - **Platform target**: `x64` or `Any CPU`
4. Save (Ctrl+S)

---

### Add UAC Elevation Manifest

#### Step 5: Create app.manifest File
1. Right-click project → **Add** → **New Item**
2. Select **"Application Manifest File"**
3. Name it: `app.manifest`
4. Click **Add**

#### Step 6: Configure Manifest for Admin Rights
1. Open `app.manifest` file
2. Find the `<requestedExecutionLevel>` section
3. Change it to:
   ```xml
   <requestedExecutionLevel level="requireAdministrator" uiAccess="false" />
   ```
4. Save the file

#### Step 7: Link Manifest to Project
1. Right-click project → **Properties**
2. Go to **Application** tab
3. Find **"Manifest"** dropdown
4. Select `app.manifest`
5. Save

---

### Install Required NuGet Packages

#### Step 8: Add Newtonsoft.Json Package
1. Right-click project → **Manage NuGet Packages**
2. Click **Browse** tab
3. Search for: `Newtonsoft.Json`
4. Select **Newtonsoft.Json** (by James Newton-King)
5. Click **Install** (latest stable version, e.g., 13.0.3)
6. Accept license agreement

---

### Project Structure Setup

#### Step 9: Create Folder Structure
1. In Solution Explorer, right-click project → **Add** → **New Folder**
2. Create folders:
   - `BrowserConfigurators`
   - `Helpers`
   - `Models`

#### Step 10: Create Core Files
Create these files in the project:

**BrowserConfigurators/ChromeConfigurator.cs**
**BrowserConfigurators/EdgeConfigurator.cs**
**BrowserConfigurators/FirefoxConfigurator.cs**
**Helpers/ProcessHelper.cs**
**Helpers/Logger.cs**
**Models/SearchEngineConfig.cs**

---

### Implementation Steps

#### Step 11: Create ProcessHelper Class
1. Right-click `Helpers` folder → **Add** → **Class**
2. Name: `ProcessHelper.cs`
3. Implement browser detection and closing logic:
   ```csharp
   using System.Diagnostics;
   
   namespace SearchEngineChanger.Helpers
   {
       public static class ProcessHelper
       {
           public static bool IsBrowserRunning(string processName)
           {
               Process[] processes = Process.GetProcessesByName(processName);
               return processes.Length > 0;
           }
           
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
           
           public static void WaitForBrowserClose(string processName, int timeoutSeconds = 10)
           {
               int elapsed = 0;
               while (IsBrowserRunning(processName) && elapsed < timeoutSeconds)
               {
                   System.Threading.Thread.Sleep(1000);
                   elapsed++;
               }
           }
       }
   }
   ```

#### Step 12: Create Logger Class
1. Right-click `Helpers` folder → **Add** → **Class**
2. Name: `Logger.cs`
3. Implement logging:
   ```csharp
   using System;
   using System.IO;
   
   namespace SearchEngineChanger.Helpers
   {
       public static class Logger
       {
           private static string logPath = Path.Combine(
               Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
               "SearchEngineChanger",
               "install.log"
           );
           
           public static void Log(string message)
           {
               try
               {
                   Directory.CreateDirectory(Path.GetDirectoryName(logPath));
                   File.AppendAllText(logPath, 
                       $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}\n");
               }
               catch { }
           }
           
           public static void LogError(string message, Exception ex)
           {
               Log($"ERROR: {message} - {ex.Message}");
           }
       }
   }
   ```

#### Step 13: Create SearchEngineConfig Model
1. Right-click `Models` folder → **Add** → **Class**
2. Name: `SearchEngineConfig.cs`
3. Add properties:
   ```csharp
   namespace SearchEngineChanger.Models
   {
       public class SearchEngineConfig
       {
           public string Domain { get; set; }
           public string SearchUrl { get; set; }
           public string SuggestionsUrl { get; set; }
           public string FaviconUrl { get; set; }
           public string ShortName { get; set; }
       }
   }
   ```

#### Step 14: Implement ChromeConfigurator
1. Right-click `BrowserConfigurators` folder → **Add** → **Class**
2. Name: `ChromeConfigurator.cs`
3. Implement Chrome configuration:
   ```csharp
   using System;
   using System.IO;
   using Newtonsoft.Json.Linq;
   using SearchEngineChanger.Helpers;
   using SearchEngineChanger.Models;
   
   namespace SearchEngineChanger.BrowserConfigurators
   {
       public static class ChromeConfigurator
       {
           public static bool Configure(SearchEngineConfig config)
           {
               try
               {
                   string preferencesPath = Path.Combine(
                       Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                       @"Google\Chrome\User Data\Default\Preferences"
                   );
                   
                   if (!File.Exists(preferencesPath))
                   {
                       Logger.Log("Chrome preferences file not found");
                       return false;
                   }
                   
                   // Read existing preferences
                   string json = File.ReadAllText(preferencesPath);
                   JObject preferences = JObject.Parse(json);
                   
                   // Create search engine data
                   JObject templateUrlData = new JObject
                   {
                       ["short_name"] = config.ShortName,
                       ["keyword"] = config.Domain,
                       ["url"] = config.SearchUrl,
                       ["suggestions_url"] = config.SuggestionsUrl,
                       ["favicon_url"] = config.FaviconUrl,
                       ["safe_for_autoreplace"] = true,
                       ["input_encodings"] = new JArray("UTF-8")
                   };
                   
                   JObject defaultSearchProviderData = new JObject
                   {
                       ["template_url_data"] = templateUrlData
                   };
                   
                   // Update preferences
                   preferences["default_search_provider_data"] = defaultSearchProviderData;
                   preferences["default_search_provider"] = config.Domain;
                   
                   // Write back
                   File.WriteAllText(preferencesPath, preferences.ToString(Newtonsoft.Json.Formatting.Indented));
                   
                   Logger.Log($"Chrome configured successfully with domain: {config.Domain}");
                   return true;
               }
               catch (Exception ex)
               {
                   Logger.LogError("Failed to configure Chrome", ex);
                   return false;
               }
           }
           
           public static bool IsInstalled()
           {
               string chromePath = Path.Combine(
                   Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                   @"Google\Chrome\User Data"
               );
               return Directory.Exists(chromePath);
           }
       }
   }
   ```

#### Step 15: Implement EdgeConfigurator
1. Right-click `BrowserConfigurators` folder → **Add** → **Class**
2. Name: `EdgeConfigurator.cs`
3. Implement Edge configuration (similar to Chrome):
   ```csharp
   using System;
   using System.IO;
   using Newtonsoft.Json.Linq;
   using SearchEngineChanger.Helpers;
   using SearchEngineChanger.Models;
   
   namespace SearchEngineChanger.BrowserConfigurators
   {
       public static class EdgeConfigurator
       {
           public static bool Configure(SearchEngineConfig config)
           {
               try
               {
                   string preferencesPath = Path.Combine(
                       Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                       @"Microsoft\Edge\User Data\Default\Preferences"
                   );
                   
                   if (!File.Exists(preferencesPath))
                   {
                       Logger.Log("Edge preferences file not found");
                       return false;
                   }
                   
                   // Same logic as Chrome (Edge is Chromium-based)
                   string json = File.ReadAllText(preferencesPath);
                   JObject preferences = JObject.Parse(json);
                   
                   JObject templateUrlData = new JObject
                   {
                       ["short_name"] = config.ShortName,
                       ["keyword"] = config.Domain,
                       ["url"] = config.SearchUrl,
                       ["suggestions_url"] = config.SuggestionsUrl,
                       ["favicon_url"] = config.FaviconUrl,
                       ["safe_for_autoreplace"] = true,
                       ["input_encodings"] = new JArray("UTF-8")
                   };
                   
                   JObject defaultSearchProviderData = new JObject
                   {
                       ["template_url_data"] = templateUrlData
                   };
                   
                   preferences["default_search_provider_data"] = defaultSearchProviderData;
                   preferences["default_search_provider"] = config.Domain;
                   
                   File.WriteAllText(preferencesPath, preferences.ToString(Newtonsoft.Json.Formatting.Indented));
                   
                   Logger.Log($"Edge configured successfully with domain: {config.Domain}");
                   return true;
               }
               catch (Exception ex)
               {
                   Logger.LogError("Failed to configure Edge", ex);
                   return false;
               }
           }
           
           public static bool IsInstalled()
           {
               string edgePath = Path.Combine(
                   Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                   @"Microsoft\Edge\User Data"
               );
               return Directory.Exists(edgePath);
           }
       }
   }
   ```

#### Step 16: Implement FirefoxConfigurator
1. Right-click `BrowserConfigurators` folder → **Add** → **Class**
2. Name: `FirefoxConfigurator.cs`
3. Implement Firefox configuration:
   ```csharp
   using System;
   using System.IO;
   using System.Linq;
   using System.Text.RegularExpressions;
   using SearchEngineChanger.Helpers;
   using SearchEngineChanger.Models;
   
   namespace SearchEngineChanger.BrowserConfigurators
   {
       public static class FirefoxConfigurator
       {
           public static bool Configure(SearchEngineConfig config)
           {
               try
               {
                   string profilesIniPath = Path.Combine(
                       Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                       @"Mozilla\Firefox\profiles.ini"
                   );
                   
                   if (!File.Exists(profilesIniPath))
                   {
                       Logger.Log("Firefox profiles.ini not found");
                       return false;
                   }
                   
                   string defaultProfile = GetDefaultProfile(profilesIniPath);
                   if (string.IsNullOrEmpty(defaultProfile))
                   {
                       Logger.Log("Could not find default Firefox profile");
                       return false;
                   }
                   
                   string prefsPath = Path.Combine(
                       Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                       @"Mozilla\Firefox\Profiles",
                       defaultProfile,
                       "prefs.js"
                   );
                   
                   if (!File.Exists(prefsPath))
                   {
                       Logger.Log("Firefox prefs.js not found");
                       return false;
                   }
                   
                   // Read existing prefs
                   var prefs = File.ReadAllLines(prefsPath).ToList();
                   
                   // Remove existing search engine preferences
                   prefs.RemoveAll(line => 
                       line.Contains("browser.search.defaultenginename") || 
                       line.Contains("browser.search.selectedEngine"));
                   
                   // Add new preferences
                   prefs.Add($"user_pref(\"browser.search.defaultenginename\", \"{config.Domain}\");");
                   prefs.Add($"user_pref(\"browser.search.selectedEngine\", \"{config.Domain}\");");
                   
                   // Write back
                   File.WriteAllLines(prefsPath, prefs);
                   
                   Logger.Log($"Firefox configured successfully with domain: {config.Domain}");
                   return true;
               }
               catch (Exception ex)
               {
                   Logger.LogError("Failed to configure Firefox", ex);
                   return false;
               }
           }
           
           private static string GetDefaultProfile(string profilesIniPath)
           {
               try
               {
                   var lines = File.ReadAllLines(profilesIniPath);
                   string currentSection = null;
                   bool isDefault = false;
                   string path = null;
                   
                   foreach (var line in lines)
                   {
                       if (line.StartsWith("[") && line.EndsWith("]"))
                       {
                           currentSection = line;
                           isDefault = false;
                           path = null;
                       }
                       else if (line.StartsWith("Default=") && line.Contains("1"))
                       {
                           isDefault = true;
                       }
                       else if (line.StartsWith("Path=") && isDefault)
                       {
                           path = line.Substring(5);
                           break;
                       }
                   }
                   
                   return path;
               }
               catch
               {
                   return null;
               }
           }
           
           public static bool IsInstalled()
           {
               string firefoxPath = Path.Combine(
                   Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                   @"Mozilla\Firefox"
               );
               return Directory.Exists(firefoxPath);
           }
       }
   }
   ```

#### Step 17: Implement Main Program
1. Open `Program.cs`
2. Replace with main program logic:
   ```csharp
   using System;
   using System.Security.Principal;
   using System.Windows.Forms;
   using SearchEngineChanger.BrowserConfigurators;
   using SearchEngineChanger.Helpers;
   using SearchEngineChanger.Models;
   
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
                   MessageBox.Show(
                       "This application requires administrator privileges.\n\n" +
                       "Please right-click and select 'Run as administrator'.",
                       "Elevation Required",
                       MessageBoxButtons.OK,
                       MessageBoxIcon.Warning
                   );
                   return;
               }
               
               // Domain configuration (can be passed as argument or hardcoded)
               string domain = args.Length > 0 ? args[0] : "search.yahoo.com";
               
               // Create search engine configuration
               var config = new SearchEngineConfig
               {
                   Domain = domain,
                   ShortName = "Yahoo",
                   SearchUrl = $"https://{domain}/search?p={{searchTerms}}",
                   SuggestionsUrl = $"https://{domain}/sugg/ie?output=fxjson&command={{searchTerms}}",
                   FaviconUrl = $"https://{domain}/favicon.ico"
               };
               
               Logger.Log($"Starting search engine configuration for: {domain}");
               
               // Check for running browsers
               bool chromeRunning = ProcessHelper.IsBrowserRunning("chrome");
               bool edgeRunning = ProcessHelper.IsBrowserRunning("msedge");
               bool firefoxRunning = ProcessHelper.IsBrowserRunning("firefox");
               
               if (chromeRunning || edgeRunning || firefoxRunning)
               {
                   DialogResult result = MessageBox.Show(
                       "Browsers must be closed to modify settings.\n\n" +
                       "Would you like to close them now?",
                       "Close Browsers",
                       MessageBoxButtons.YesNo,
                       MessageBoxIcon.Question
                   );
                   
                   if (result == DialogResult.Yes)
                   {
                       if (chromeRunning)
                       {
                           ProcessHelper.CloseBrowser("chrome");
                           ProcessHelper.WaitForBrowserClose("chrome");
                       }
                       if (edgeRunning)
                       {
                           ProcessHelper.CloseBrowser("msedge");
                           ProcessHelper.WaitForBrowserClose("msedge");
                       }
                       if (firefoxRunning)
                       {
                           ProcessHelper.CloseBrowser("firefox");
                           ProcessHelper.WaitForBrowserClose("firefox");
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
               bool chromeSuccess = false;
               bool edgeSuccess = false;
               bool firefoxSuccess = false;
               
               if (ChromeConfigurator.IsInstalled())
               {
                   chromeSuccess = ChromeConfigurator.Configure(config);
               }
               
               if (EdgeConfigurator.IsInstalled())
               {
                   edgeSuccess = EdgeConfigurator.Configure(config);
               }
               
               if (FirefoxConfigurator.IsInstalled())
               {
                   firefoxSuccess = FirefoxConfigurator.Configure(config);
               }
               
               // Show results
               string message = "Search engine configuration completed:\n\n";
               message += $"Chrome: {(chromeSuccess ? "✓ Configured" : ChromeConfigurator.IsInstalled() ? "✗ Failed" : "Not installed")}\n";
               message += $"Edge: {(edgeSuccess ? "✓ Configured" : EdgeConfigurator.IsInstalled() ? "✗ Failed" : "Not installed")}\n";
               message += $"Firefox: {(firefoxSuccess ? "✓ Configured" : FirefoxConfigurator.IsInstalled() ? "✗ Failed" : "Not installed")}\n\n";
               message += "Please restart your browsers to see the changes.";
               
               MessageBox.Show(
                   message,
                   "Configuration Complete",
                   MessageBoxButtons.OK,
                   firefoxSuccess || chromeSuccess || edgeSuccess ? MessageBoxIcon.Information : MessageBoxIcon.Warning
               );
               
               Logger.Log("Configuration process completed");
           }
           
           static bool IsAdministrator()
           {
               WindowsIdentity identity = WindowsIdentity.GetCurrent();
               WindowsPrincipal principal = new WindowsPrincipal(identity);
               return principal.IsInRole(WindowsBuiltInRole.Administrator);
           }
       }
   }
   ```

#### Step 18: Add Required Using Statements
Ensure all files have proper using statements. Add to `Program.cs` if needed:
```csharp
using System;
using System.Security.Principal;
using System.Windows.Forms;
```

---

### Build Configuration

#### Step 19: Configure Project for Single EXE
1. Right-click project → **Properties**
2. Go to **Publish** tab (or right-click project → **Publish**)
3. Click **Edit** or configure publish settings:
   - **Deployment mode**: `Self-contained`
   - **Target runtime**: `win-x64`
   - **File publish options**:
     - ✅ **Produce single file**
     - ✅ **Enable ReadyToRun compilation** (optional, faster startup)
     - ✅ **Trim unused code** (optional, smaller size)

#### Step 20: Edit .csproj File for Single File Output
1. Right-click project → **Edit Project File**
2. Add/modify these properties inside `<PropertyGroup>`:
   ```xml
   <PropertyGroup>
     <OutputType>WinExe</OutputType>
     <TargetFramework>net6.0-windows</TargetFramework>
     <UseWindowsForms>true</UseWindowsForms>
     <ApplicationManifest>app.manifest</ApplicationManifest>
     <PublishSingleFile>true</PublishSingleFile>
     <SelfContained>true</SelfContained>
     <RuntimeIdentifier>win-x64</RuntimeIdentifier>
     <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
   </PropertyGroup>
   ```

---

### Build and Test

#### Step 21: Build the Project
1. In Visual Studio: **Build** → **Build Solution** (Ctrl+Shift+B)
2. Check **Output** window for errors
3. Fix any compilation errors

#### Step 22: Test Locally
1. Right-click project → **Debug** → **Start new instance**
2. Should prompt for UAC elevation
3. Test with browsers closed
4. Verify configuration files are modified
5. Check log file in `%APPDATA%\SearchEngineChanger\install.log`

#### Step 23: Publish Single EXE
1. Right-click project → **Publish**
2. If no publish profile exists, click **New**
3. Choose **Folder** as publish target
4. Click **Publish**
5. Navigate to `bin\Release\net6.0\win-x64\publish\` (or similar)
6. Find your single EXE file: `SearchEngineChanger.exe`

#### Step 24: Test the Published EXE
1. Copy EXE to a test location
2. Right-click → **Run as administrator**
3. Test on clean machine (or VM) if possible
4. Verify it works without Visual Studio installed

---

## Part 2: Code Signing the EXE

### Prerequisites for Code Signing

#### Step 25: Obtain Code Signing Certificate
1. **Purchase certificate** from trusted CA:
   - DigiCert: https://www.digicert.com/
   - Sectigo (formerly Comodo): https://sectigo.com/
   - GlobalSign: https://www.globalsign.com/
   - Certum: https://www.certum.eu/
   
2. **Certificate types**:
   - **Standard Code Signing**: $200-400/year
   - **EV Code Signing**: $400-600/year (better trust, no SmartScreen delay)

3. **After purchase**:
   - Download certificate file (.pfx or .p12)
   - Note the password provided
   - Store securely

#### Step 26: Install Certificate on Development Machine
1. Double-click the `.pfx` file
2. Click **Next** in Certificate Import Wizard
3. Enter the certificate password
4. Select **"Mark this key as exportable"** (if you need to move it)
5. Choose **"Personal"** certificate store
6. Click **Finish**
7. Certificate is now installed

#### Step 27: Verify Certificate Installation
1. Press **Win + R**, type `certmgr.msc`, press Enter
2. Navigate to **Personal** → **Certificates**
3. Find your code signing certificate
4. Verify it shows **"You have a private key that corresponds to this certificate"**

---

### Signing the EXE

#### Step 28: Sign the EXE Using Visual Studio (Post-Build Event)

1. Right-click project → **Properties**
2. Go to **Build Events** tab
3. In **Post-build event command line**, add:
   ```batch
   "C:\Program Files (x86)\Windows Kits\10\bin\10.0.22621.0\x64\signtool.exe" sign /f "$(USERPROFILE)\Documents\certificate.pfx" /p "YOUR_CERTIFICATE_PASSWORD" /t http://timestamp.digicert.com "$(TargetPath)"
   ```
   
   **Note**: Adjust paths based on:
   - Certificate location
   - Certificate password
   - Windows SDK version (check `C:\Program Files (x86)\Windows Kits\10\bin\`)

#### Step 29: Alternative - Sign Using Command Line (Recommended)

1. **Find signtool.exe location**:
   - Usually: `C:\Program Files (x86)\Windows Kits\10\bin\<version>\x64\signtool.exe`
   - Or install Windows SDK if not found

2. **Open Command Prompt as Administrator**

3. **Navigate to your EXE location**:
   ```batch
   cd "C:\path\to\your\published\exe"
   ```

4. **Sign the EXE**:
   ```batch
   "C:\Program Files (x86)\Windows Kits\10\bin\10.0.22621.0\x64\signtool.exe" sign /f "C:\path\to\certificate.pfx" /p "YOUR_PASSWORD" /t http://timestamp.digicert.com /fd SHA256 SearchEngineChanger.exe
   ```
   
   **Parameters explained**:
   - `/f`: Path to certificate file (.pfx)
   - `/p`: Certificate password
   - `/t`: Timestamp server URL (required for long-term validity)
   - `/fd SHA256`: Use SHA256 algorithm
   - Last parameter: EXE filename

5. **Verify signature**:
   ```batch
   "C:\Program Files (x86)\Windows Kits\10\bin\10.0.22621.0\x64\signtool.exe" verify /pa SearchEngineChanger.exe
   ```

#### Step 30: Sign with Timestamp (Important for Longevity)

Always use timestamp server. Options:
- DigiCert: `http://timestamp.digicert.com`
- Sectigo: `http://timestamp.sectigo.com`
- GlobalSign: `http://timestamp.globalsign.com/tsa/r6advanced1`

**Command with timestamp**:
```batch
signtool.exe sign /f certificate.pfx /p PASSWORD /t http://timestamp.digicert.com /fd SHA256 SearchEngineChanger.exe
```

#### Step 31: Verify Signed EXE

1. **Right-click EXE** → **Properties** → **Digital Signatures** tab
2. Should show your certificate name
3. Should show **"The signature is valid"**
4. Or use command line:
   ```batch
   signtool verify /pa /v SearchEngineChanger.exe
   ```

---

### Creating Signed Single EXE Workflow

#### Step 32: Complete Build and Sign Workflow

**Option A: Manual Process**
1. Build project in Visual Studio
2. Publish single EXE (Part 1, Step 23)
3. Sign EXE using command line (Step 29)
4. Verify signature (Step 31)
5. Distribute signed EXE

**Option B: Automated with Post-Build Event**
1. Configure post-build event (Step 28)
2. Build project
3. EXE is automatically signed
4. Verify signature
5. Distribute signed EXE

**Option C: PowerShell Script (Recommended for Production)**
Create `sign-exe.ps1`:
```powershell
# Sign EXE Script
$exePath = ".\SearchEngineChanger.exe"
$certPath = "C:\path\to\certificate.pfx"
$certPassword = "YOUR_PASSWORD"
$signtool = "C:\Program Files (x86)\Windows Kits\10\bin\10.0.22621.0\x64\signtool.exe"

Write-Host "Signing $exePath..."

& $signtool sign /f $certPath /p $certPassword /t http://timestamp.digicert.com /fd SHA256 $exePath

if ($LASTEXITCODE -eq 0) {
    Write-Host "✓ Signing successful!"
    Write-Host "Verifying signature..."
    & $signtool verify /pa /v $exePath
} else {
    Write-Host "✗ Signing failed!"
    exit 1
}
```

Run: `powershell -ExecutionPolicy Bypass -File sign-exe.ps1`

---

### Troubleshooting Code Signing

#### Common Issues:

**Issue 1: "SignTool Error: No certificates were found"**
- **Solution**: Certificate not installed or wrong path. Verify certificate in certmgr.msc

**Issue 2: "SignTool Error: The specified timestamp server either could not be reached"**
- **Solution**: Check internet connection or try different timestamp server

**Issue 3: "SignTool Error: The file is in use"**
- **Solution**: Close Visual Studio or any process using the EXE

**Issue 4: "Windows Defender SmartScreen still shows warning"**
- **Solution**: 
  - EV certificates bypass SmartScreen immediately
  - Standard certificates need reputation (time + downloads)
  - Submit to Microsoft for analysis: https://www.microsoft.com/en-us/wdsi/filesubmission

---

### Final Checklist

#### Before Distribution:
- [ ] EXE is single-file and self-contained
- [ ] EXE is code signed
- [ ] Signature is verified
- [ ] Tested on clean Windows 10 machine
- [ ] Tested on clean Windows 11 machine
- [ ] Tested with all three browsers
- [ ] Tested with browsers closed
- [ ] Tested with browsers running
- [ ] UAC elevation works correctly
- [ ] Logging works correctly
- [ ] Error handling works correctly

---

## Summary

### Part 1: Single EXE Creation
- ✅ Create project in Visual Studio
- ✅ Configure for Windows EXE with UAC
- ✅ Implement browser configuration logic
- ✅ Configure for single-file self-contained output
- ✅ Publish single EXE (50-80 MB)

### Part 2: Code Signing
- ✅ Obtain code signing certificate
- ✅ Install certificate on development machine
- ✅ Sign EXE using signtool.exe
- ✅ Verify signature
- ✅ Distribute signed EXE

**Result**: Single, self-contained, code-signed EXE ready for distribution!

