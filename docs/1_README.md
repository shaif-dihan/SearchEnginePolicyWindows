# Windows Search Engine Changer

A Windows EXE installer that automatically configures a specified domain as the default search engine for Google Chrome, Microsoft Edge, and Mozilla Firefox.

## 📋 Project Overview

This project creates a Windows executable installer that automatically sets a provided domain (e.g., `search.yahoo.com`) as the default search engine in all three major browsers immediately after installation.

## 📚 Documentation

This repository contains comprehensive documentation for the project:

1. **[SUMMARY.md](SUMMARY.md)** - Quick executive summary with answers to key questions
2. **[FEASIBILITY_ANALYSIS.md](FEASIBILITY_ANALYSIS.md)** - Detailed feasibility assessment and development plan
3. **[TECHNICAL_IMPLEMENTATION.md](TECHNICAL_IMPLEMENTATION.md)** - Technical implementation details and code examples
4. **[9_POLICY_BLOCKED_2026.md](9_POLICY_BLOCKED_2026.md)** - 2026 update: why Chrome/Edge may block default-search policies on unmanaged machines, and what to do

## 🎯 Key Questions Answered

### 1. Is this feasible?
**YES** - Technically feasible with 75-90% success rate depending on browser and system configuration.

### 2. What permissions are needed?
- **Administrator/Elevated privileges** (required)
- File system read/write access to browser profile directories
- Process management to check/close browsers

### 3. What technology stack?
**Recommended: C# (.NET 6+ or .NET Framework 4.8)**
- Native Windows integration
- Easy file/registry access
- Built-in JSON parsing
- Can create single EXE file

### 4. Development plan?
**12-15 days** for production-ready solution:
- Phase 1: Research & Setup (2 days)
- Phase 2: Core Development (3 days)
- Phase 3: User Experience (2 days)
- Phase 4: Testing (3 days)
- Phase 5: Packaging (2 days)

## 🚀 Quick Start

### Prerequisites
- Windows 10 or Windows 11
- Visual Studio 2022 (Community Edition is free)
- .NET 6+ SDK or .NET Framework 4.8
- Test browsers: Chrome, Edge, Firefox

### Development Setup
1. Install Visual Studio 2022
2. Create new C# Windows Forms or Console Application
3. Configure project for single-file EXE output
4. Add UAC manifest for elevation
5. Implement browser configuration modules

## 🔧 Technical Details

### Browser Configuration Locations

**Chrome:**
```
%LOCALAPPDATA%\Google\Chrome\User Data\Default\Preferences
```

**Edge:**
```
%LOCALAPPDATA%\Microsoft\Edge\User Data\Default\Preferences
```

**Firefox:**
```
%APPDATA%\Mozilla\Firefox\Profiles\<profile-id>\prefs.js
```

### How It Works

1. User runs EXE → UAC prompt appears
2. User grants admin rights → Installer proceeds
3. Detect installed browsers
4. Check if browsers are running → Prompt to close if needed
5. Modify browser configuration files
6. Verify changes were applied

## ⚠️ Important Considerations

### Security & Compliance
- **User Consent**: Always inform users what the installer does
- **Code Signing**: Recommended to reduce antivirus false positives
- **Transparency**: Be clear about browser modifications
- **Reversibility**: Consider providing option to revert changes

### Limitations
- Browsers must be closed during installation for reliable modification
- Some antivirus software may flag the installer
- Browser updates may require code updates
- Windows security policies may affect functionality

## 📊 Success Criteria

✅ **Solution is successful if**:
- EXE installs without errors
- Automatically detects installed browsers
- Successfully modifies Chrome default search engine
- Successfully modifies Edge default search engine
- Successfully modifies Firefox default search engine
- Changes persist after browser restart
- Works on Windows 10 and Windows 11
- Handles missing browsers gracefully

## 🧪 Testing Checklist

- [ ] Test on Windows 10
- [ ] Test on Windows 11
- [ ] Test with Chrome only installed
- [ ] Test with Edge only installed
- [ ] Test with Firefox only installed
- [ ] Test with all browsers installed
- [ ] Test with browsers running
- [ ] Test with browsers closed
- [ ] Test with no browsers installed
- [ ] Verify changes persist after browser restart
- [ ] Test with antivirus enabled
- [ ] Test UAC elevation denial

## 📝 Project Structure

```
WindowsSearchEngine/
├── README.md                          # This file
├── SUMMARY.md                         # Executive summary
├── FEASIBILITY_ANALYSIS.md            # Detailed feasibility analysis
├── TECHNICAL_IMPLEMENTATION.md        # Implementation guide
└── SearchEngineChanger/               # (To be created)
    ├── Program.cs                     # Main entry point
    ├── BrowserConfigurator.cs         # Core logic
    ├── ChromeConfigurator.cs          # Chrome implementation
    ├── EdgeConfigurator.cs            # Edge implementation
    ├── FirefoxConfigurator.cs         # Firefox implementation
    ├── ProcessHelper.cs               # Process management
    ├── Logger.cs                      # Logging utility
    └── app.manifest                   # UAC elevation manifest
```

## 🔄 Next Steps

1. Review the documentation files
2. Set up development environment
3. Create project structure
4. Start with Chrome implementation (simplest case)
5. Add Edge support
6. Add Firefox support
7. Comprehensive testing
8. Package as single EXE

## 📖 Additional Resources

- [Chrome Preferences File Format](https://chromium.googlesource.com/chromium/src/+/main/docs/user_data_dir.md)
- [Firefox Profile Configuration](https://support.mozilla.org/en-US/kb/profiles-where-firefox-stores-user-data)
- [Windows UAC Elevation](https://docs.microsoft.com/en-us/windows/win32/uxguide/winenv-uac)

## ⚖️ License & Legal

**Important**: This tool modifies browser settings programmatically. Ensure:
- User consent is obtained
- Compliance with software distribution policies
- Clear communication about what changes are made
- Option to revert changes if needed

---

**Status**: 📋 Planning & Analysis Complete - Ready for Development

For detailed information, please refer to the documentation files listed above.

