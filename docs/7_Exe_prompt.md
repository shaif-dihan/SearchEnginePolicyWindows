# Development Prompt: Windows Search Engine Changer EXE (Hybrid Approach)

## Project Overview

Create a Windows EXE installer application that automatically sets a specified domain (e.g., `search.yahoo.com`) as the default search engine for Google Chrome, Microsoft Edge, and Mozilla Firefox. The application must use a **hybrid approach**: primary method uses official browser policies (registry for Chrome/Edge, distribution folder for Firefox), with file-based modifications as fallback for compatibility.

---

## Core Requirements

### Functional Requirements

1. **Automatic Configuration**: When run as administrator, the EXE must automatically configure the default search engine in all installed browsers without user interaction.

2. **Browser Support**: Must support:
   - Google Chrome (latest versions)
   - Microsoft Edge (latest versions)
   - Mozilla Firefox (latest versions)

3. **Hybrid Approach**:
   - **Primary Method**: Use official browser policies (registry for Chrome/Edge, policies.json for Firefox)
   - **Fallback Method**: Use direct file modification if policy method fails or is unsupported

4. **Browser Process Handling**: 
   - Detect if browsers are running
   - Prompt user to close browsers if needed
   - Wait for browsers to close before modification

5. **Backup & Restore**:
   - Backup original settings before modification
   - Provide restore functionality via command-line argument (`--restore`)

6. **Logging**:
   - Log to file: `%PROGRAMDATA%\SearchEngineChanger\installer.log`
   - Log to Windows Event Log (source: "SearchEngineChanger")
   - Include timestamps and error details

7. **Error Handling**: Gracefully handle:
   - Browsers not installed
   - Permission errors
   - File/registry access failures
   - Browser processes that won't close

### Technical Requirements

1. **Platform**: Windows 10/11 (x64 and x86 support)
2. **Framework**: .NET 6.0 (Windows Forms)
3. **Output**: Single-file, self-contained EXE (50-80 MB)
4. **UAC**: Must require administrator privileges (manifest)
5. **Dependencies**: Minimal external dependencies (Newtonsoft.Json for JSON parsing)

---

## Architecture

### Project Structure

```
SearchEngineChanger/
├── Program.cs                          # Main entry point
├── app.manifest                        # UAC elevation manifest
├── BrowserModules/
│   ├── ChromeModule.cs                 # Chrome configuration (policy + fallback)
│   ├── EdgeModule.cs                   # Edge configuration (policy + fallback)
│   └── FirefoxModule.cs                # Firefox configuration (policy + fallback)
├── Helpers/
│   ├── RegistryHelper.cs               # Registry read/write utilities
│   ├── FileHelper.cs                   # File operations utilities
│   ├── ProcessHelper.cs                # Browser process detection/management
│   ├── BackupHelper.cs                 # Backup/restore functionality
│   └── Logger.cs                       # Dual logging (file + Event Log)
├── Models/
│   └── SearchEngineConfig.cs           # Configuration model
└── SearchEngineChanger.csproj          # Project file
```

### Configuration Model

```csharp
public record SearchEngineConfig
(
    string Domain,           // e.g., "search.yahoo.com"
    string DisplayName,      // e.g., "Yahoo"
    string Keyword,          // e.g., "yahoo.com"
    string SearchUrl,        // e.g., "https://search.yahoo.com/search?p={searchTerms}"
    string SuggestUrl,       // e.g., "https://search.yahoo.com/sugg/ie?output=fxjson&command={searchTerms}"
    string IconUrl           // e.g., "https://search.yahoo.com/favicon.ico"
);
```

---

## Implementation Details

### 1. Chrome Configuration (Hybrid)

#### Primary Method: Registry Policies
- **Location**: `HKEY_CURRENT_USER\Software\Policies\Google\Chrome`
- **Keys to set**:
  - `DefaultSearchProviderEnabled` (DWORD: 1)
  - `DefaultSearchProviderName` (String: DisplayName)
  - `DefaultSearchProviderKeyword` (String: Keyword)
  - `DefaultSearchProviderSearchURL` (String: SearchUrl)
  - `DefaultSearchProviderSuggestURL` (String: SuggestUrl)
  - `DefaultSearchProviderIconURL` (String: IconUrl)

#### Fallback Method: JSON Preferences File
- **Location**: `%LOCALAPPDATA%\Google\Chrome\User Data\Default\Preferences`
- **Modify**: `default_search_provider_data` and `default_search_provider` in JSON
- **Use when**: Policy method fails or Chrome version doesn't support policies

#### Implementation Flow:
```csharp
public static bool Configure(SearchEngineConfig config)
{
    // 1. Try policy method first
    if (TryPolicyMethod(config))
        return true;
    
    // 2. Fallback to JSON file method
    if (TryJsonFileMethod(config))
        return true;
    
    return false;
}
```

### 2. Edge Configuration (Hybrid)

#### Primary Method: Registry Policies
- **Location**: `HKEY_CURRENT_USER\Software\Policies\Microsoft\Edge`
- **Same keys as Chrome** (Edge is Chromium-based)

#### Fallback Method: JSON Preferences File
- **Location**: `%LOCALAPPDATA%\Microsoft\Edge\User Data\Default\Preferences`
- **Same approach as Chrome fallback**

### 3. Firefox Configuration (Hybrid)

#### Primary Method: Distribution Policies
- **Location**: `{FirefoxInstallDir}\distribution\policies.json`
- **Find Firefox path**: `HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\App Paths\firefox.exe`
- **Create policies.json**:
```json
{
  "policies": {
    "SearchEngines": {
      "Add": [{
        "Name": "Yahoo",
        "Alias": "yahoo.com",
        "Description": "Yahoo Search",
        "Method": "GET",
        "TemplateURL": "https://search.yahoo.com/search?p=%SEARCH%",
        "SuggestURL": "https://search.yahoo.com/sugg/ie?output=fxjson&command=%SEARCH%"
      }],
      "Default": "Yahoo"
    },
    "SearchDefault": "Yahoo"
  }
}
```

#### Fallback Method: prefs.js Modification
- **Location**: `%APPDATA%\Mozilla\Firefox\Profiles\<profile-id>\prefs.js`
- **Parse profiles.ini** to find default profile
- **Add/Modify**:
  - `user_pref("browser.search.defaultenginename", "yahoo");`
  - `user_pref("browser.search.selectedEngine", "yahoo");`

### 4. Helper Classes

#### RegistryHelper
- Methods: `WriteString()`, `WriteDword()`, `ReadString()`, `ReadDword()`
- Use `RegistryView.Registry64` for 64-bit registry access
- Handle both `HKEY_CURRENT_USER` and `HKEY_LOCAL_MACHINE`

#### ProcessHelper
- `IsBrowserRunning(string processName)` - Check if browser is running
- `CloseBrowser(string processName, bool force)` - Close browser gracefully or forcefully
- `WaitForBrowserClose(string processName, int timeout)` - Wait for browser to close

#### BackupHelper
- `BackupRegistry(RegistryHive hive, string subKey)` - Backup registry keys to JSON
- `BackupFile(string filePath)` - Backup file with timestamp
- `BackupDirectory(string directory)` - Backup directory contents
- `Restore()` - Restore from backup when `--restore` argument is used
- **Backup location**: `%PROGRAMDATA%\SearchEngineChanger\backup-{timestamp}.json`

#### Logger
- `Info(string message)` - Log information
- `Error(string message, Exception ex)` - Log errors
- Write to both file and Windows Event Log
- **File location**: `%PROGRAMDATA%\SearchEngineChanger\installer.log`

### 5. Main Program Flow

```csharp
static void Main(string[] args)
{
    // 1. Check for restore mode
    if (args.Length > 0 && args[0] == "--restore")
    {
        BackupHelper.Restore();
        return;
    }
    
    // 2. Verify administrator privileges
    if (!IsAdministrator())
    {
        ShowError("Administrator privileges required");
        return;
    }
    
    // 3. Initialize logger
    Logger.Info("Search Engine Changer started");
    
    // 4. Create configuration (hardcoded or from args)
    var config = new SearchEngineConfig(...);
    
    // 5. Check for running browsers
    var runningBrowsers = DetectRunningBrowsers();
    if (runningBrowsers.Any())
    {
        if (!PromptCloseBrowsers(runningBrowsers))
            return;
        CloseBrowsers(runningBrowsers);
        WaitForBrowsersToClose(runningBrowsers);
    }
    
    // 6. Configure each browser (with backup)
    var results = new Dictionary<string, bool>();
    
    if (ChromeModule.IsInstalled())
    {
        BackupHelper.BackupChrome();
        results["Chrome"] = ChromeModule.Configure(config);
    }
    
    if (EdgeModule.IsInstalled())
    {
        BackupHelper.BackupEdge();
        results["Edge"] = EdgeModule.Configure(config);
    }
    
    if (FirefoxModule.IsInstalled())
    {
        BackupHelper.BackupFirefox();
        results["Firefox"] = FirefoxModule.Configure(config);
    }
    
    // 7. Show results and log
    ShowResults(results);
    Logger.Info("Configuration completed");
}
```

---

## Build Configuration

### .csproj Settings

```xml
<PropertyGroup>
  <OutputType>WinExe</OutputType>
  <TargetFramework>net6.0-windows</TargetFramework>
  <UseWindowsForms>true</UseWindowsForms>
  <ApplicationManifest>app.manifest</ApplicationManifest>
  
  <!-- Single-file publish -->
  <PublishSingleFile>true</PublishSingleFile>
  <SelfContained>true</SelfContained>
  <RuntimeIdentifier>win-x64</RuntimeIdentifier>
  <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
  <TrimMode>link</TrimMode>
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
</ItemGroup>
```

### app.manifest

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

---

## Error Handling Requirements

1. **Graceful Degradation**: If one browser fails, continue with others
2. **Clear Error Messages**: Show user-friendly error messages
3. **Logging**: Log all errors with full exception details
4. **Rollback**: If critical error occurs, attempt to restore backups

---

## Testing Requirements

### Test Scenarios

1. **Clean Installation**:
   - All browsers installed, all closed
   - All browsers installed, some running
   - Only some browsers installed

2. **Policy Method**:
   - Verify registry keys are created
   - Verify policies are applied after browser restart
   - Test on Windows 10 and Windows 11

3. **Fallback Method**:
   - Test with older Chrome versions
   - Test when registry access fails
   - Verify JSON file modifications

4. **Backup/Restore**:
   - Verify backups are created
   - Test restore functionality
   - Verify original settings are restored

5. **Edge Cases**:
   - Multiple Chrome/Edge profiles
   - Multiple Firefox profiles
   - Browsers that won't close
   - Insufficient permissions
   - Corrupted browser profiles

---

## User Experience

### UI/UX Requirements

1. **Silent Operation**: No GUI needed, but show summary dialog at end
2. **Progress Feedback**: Show which browser is being configured
3. **Result Summary**: Display success/failure for each browser
4. **Error Messages**: Clear, actionable error messages
5. **Restore Option**: Mention restore option in error messages

### Example Result Dialog

```
Search Engine Configuration Complete

Chrome: ✓ Configured
Edge: ✓ Configured  
Firefox: ✓ Configured

Please restart your browsers to see the changes.

Note: To restore original settings, run:
SearchEngineChanger.exe --restore
```

---

## Code Quality Requirements

1. **Error Handling**: Try-catch blocks around all critical operations
2. **Logging**: Log all operations (success and failure)
3. **Comments**: Clear comments explaining policy vs fallback methods
4. **Code Organization**: Separate concerns (modules, helpers, models)
5. **Validation**: Validate all inputs and file paths
6. **Resource Management**: Proper disposal of registry keys, file streams

---

## Deliverables

1. **Complete C# Solution**:
   - All source files
   - Project file (.csproj)
   - Manifest file (app.manifest)

2. **Build Instructions**:
   - How to build in Visual Studio
   - How to publish single-file EXE
   - Build configurations for x64 and x86

3. **Testing Documentation**:
   - Test scenarios covered
   - Known limitations
   - Browser version compatibility

4. **Usage Documentation**:
   - How to run the EXE
   - Command-line arguments
   - Restore procedure

---

## Success Criteria

The application is successful if:

✅ EXE runs and prompts for UAC elevation  
✅ Automatically detects installed browsers  
✅ Successfully configures Chrome using policy method (or fallback)  
✅ Successfully configures Edge using policy method (or fallback)  
✅ Successfully configures Firefox using policy method (or fallback)  
✅ Changes persist after browser restart  
✅ Backup functionality works correctly  
✅ Restore functionality works correctly  
✅ Logging works (file + Event Log)  
✅ Works on Windows 10 x64/x86  
✅ Works on Windows 11 x64/x86  
✅ Handles all error scenarios gracefully  
✅ Single-file EXE is self-contained (no external dependencies)  

---

## Implementation Priority

1. **Phase 1**: Core functionality (policy methods for all browsers)
2. **Phase 2**: Fallback methods (file-based modifications)
3. **Phase 3**: Backup/restore system
4. **Phase 4**: Enhanced logging and error handling
5. **Phase 5**: Testing and refinement

---

## Notes

- **Domain Configuration**: The domain should be configurable (hardcoded in code or passed as argument). Default: `search.yahoo.com`
- **Silent Mode**: Consider adding `--silent` flag for automated deployments
- **Multi-Profile Support**: Handle multiple browser profiles (especially Firefox)
- **Version Detection**: Detect browser versions to determine which method to use
- **Policy Validation**: Verify policies are actually applied after browser restart

---

## Additional Considerations

1. **Security**: Ensure no security vulnerabilities in file/registry operations
2. **Performance**: Optimize for quick execution (< 5 seconds on average)
3. **Compatibility**: Test with latest browser versions and older versions
4. **Documentation**: Inline code comments should explain the hybrid approach
5. **Maintainability**: Code should be easy to update when browser APIs change

---

**Start implementing this application following the hybrid approach: policy-based methods as primary, file-based methods as fallback. Ensure robust error handling, comprehensive logging, and backup/restore functionality throughout.**

