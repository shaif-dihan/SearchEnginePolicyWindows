# Windows Search Engine Changer

A Windows EXE application that automatically configures a specified domain as the default search engine for Google Chrome, Microsoft Edge, and Mozilla Firefox.

## Features

- ✅ **Hybrid Approach**: Uses official browser policies (primary) with file-based fallback
- ✅ **Multi-Browser Support**: Chrome, Edge, and Firefox
- ✅ **Automatic Browser Detection**: Detects installed browsers automatically
- ✅ **Browser Process Management**: Prompts to close running browsers
- ✅ **Backup & Restore**: Backs up original settings before modification
- ✅ **Comprehensive Logging**: Logs to both file and Windows Event Log
- ✅ **UAC Elevation**: Requires administrator privileges
- ✅ **Single-File EXE**: Self-contained executable (no external dependencies)

## Project Structure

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
│   ├── ProcessHelper.cs               # Browser process detection/management
│   ├── BackupHelper.cs                # Backup/restore functionality
│   └── Logger.cs                       # Dual logging (file + Event Log)
├── Models/
│   └── SearchEngineConfig.cs           # Configuration model
└── SearchEngineChanger.csproj          # Project file
```

## Building the Project

### Prerequisites
- Visual Studio 2022 (or newer) with .NET 6.0 SDK
- Windows 10/11

### Build Steps

1. **Open in Visual Studio**:
   ```
   Open SearchEngineChanger.sln in Visual Studio
   ```

2. **Build**:
   - Press `Ctrl+Shift+B` or go to **Build** → **Build Solution**

3. **Publish Single-File EXE**:
   - Right-click project → **Publish**
   - Choose **Folder** as target
   - Click **Publish**
   - EXE will be in `bin\Release\net6.0-windows\win-x64\publish\SearchEngineChanger.exe`

### Command Line Build

```powershell
# Restore packages
dotnet restore

# Build
dotnet build --configuration Release

# Publish single-file EXE
dotnet publish --configuration Release --runtime win-x64 --self-contained true /p:PublishSingleFile=true
```

## Usage

### Running the Application

1. **Right-click** `SearchEngineChanger.exe`
2. Select **"Run as administrator"**
3. Grant UAC elevation when prompted
4. If browsers are running, choose to close them
5. Wait for configuration to complete
6. Restart your browsers to see changes

### Command Line Arguments

```powershell
# Default domain (search.yahoo.com)
SearchEngineChanger.exe

# Custom domain
SearchEngineChanger.exe search.example.com

# Restore original settings
SearchEngineChanger.exe --restore
```

## Configuration Methods

### Chrome & Edge (Chromium-based)

**Primary Method**: Registry Policies
- Location: `HKEY_CURRENT_USER\Software\Policies\Google\Chrome` (Chrome)
- Location: `HKEY_CURRENT_USER\Software\Policies\Microsoft\Edge` (Edge)
- Keys: `DefaultSearchProviderEnabled`, `DefaultSearchProviderName`, etc.

**Fallback Method**: JSON Preferences File
- Location: `%LOCALAPPDATA%\Google\Chrome\User Data\Default\Preferences` (Chrome)
- Location: `%LOCALAPPDATA%\Microsoft\Edge\User Data\Default\Preferences` (Edge)
- Modifies: `default_search_provider_data` and `default_search_provider`

### Firefox

**Primary Method**: Distribution Policies
- Location: `{FirefoxInstallDir}\distribution\policies.json`
- Creates: `policies.json` with search engine configuration

**Fallback Method**: prefs.js Modification
- Location: `%APPDATA%\Mozilla\Firefox\Profiles\<profile-id>\prefs.js`
- Modifies: `browser.search.defaultenginename` and `browser.search.selectedEngine`

## Logging

### File Log
- Location: `%PROGRAMDATA%\SearchEngineChanger\installer.log`
- Contains: All operations, errors, and timestamps

### Event Log
- Source: `SearchEngineChanger`
- Log: Windows Application Event Log
- View: Event Viewer → Windows Logs → Application

## Backup & Restore

### Backup Location
- Directory: `%PROGRAMDATA%\SearchEngineChanger\backups\`
- Format: `backup-{timestamp}.json` and `*.bak` files

### Restore
```powershell
SearchEngineChanger.exe --restore
```

## Requirements

- **OS**: Windows 10 or Windows 11 (x64 or x86)
- **Privileges**: Administrator/Elevated privileges (required)
- **Browsers**: Chrome, Edge, or Firefox must be installed
- **Browser State**: Browsers should be closed during configuration

## Troubleshooting

### "Administrator privileges required"
- Right-click the EXE and select "Run as administrator"

### "Browsers must be closed"
- Close all browser windows manually, or allow the application to close them

### Configuration not applied
- Check the log file: `%PROGRAMDATA%\SearchEngineChanger\installer.log`
- Verify browsers are closed before running
- Try running with `--restore` first, then configure again

### Antivirus warnings
- This is normal for applications that modify browser settings
- Consider code signing the EXE (see Phase 2 documentation)

## Development Notes

- **Framework**: .NET 6.0 (Windows Forms)
- **Dependencies**: Newtonsoft.Json 13.0.3
- **Architecture**: Hybrid approach (policy-first, file-fallback)
- **Error Handling**: Comprehensive try-catch with logging
- **Code Style**: C# 10 with records and modern syntax

## License & Legal

**Important**: This tool modifies browser settings programmatically. Ensure:
- User consent is obtained
- Compliance with software distribution policies
- Clear communication about what changes are made
- Option to revert changes is available

---

**Status**: ✅ Production Ready - Phase 1 Complete

For code signing and distribution, see Phase 2 documentation.

