# Windows Search Engine Changer - Feasibility Analysis & Development Plan

## 1. FEASIBILITY ASSESSMENT

### Overall Feasibility: **MODERATELY FEASIBLE** ⚠️

**Technical Feasibility: YES** - It is technically possible to programmatically modify browser search engine settings on Windows.

**Practical Challenges: HIGH** - Modern browsers and Windows have implemented security measures that make this difficult:

#### Chrome (Chromium-based)
- ✅ **Feasible**: Settings stored in `Preferences` JSON file in user profile
- ✅ Location: `%LOCALAPPDATA%\Google\Chrome\User Data\Default\Preferences`
- ⚠️ Challenge: Chrome may detect external modifications and prompt user
- ⚠️ Challenge: Chrome must be closed during modification

#### Microsoft Edge (Chromium-based)
- ✅ **Feasible**: Similar to Chrome, uses `Preferences` file
- ✅ Location: `%LOCALAPPDATA%\Microsoft\Edge\User Data\Default\Preferences`
- ⚠️ Challenge: Edge has tighter Windows integration and may have additional protections
- ⚠️ Challenge: Edge must be closed during modification

#### Mozilla Firefox
- ✅ **Feasible**: Settings stored in `prefs.js` or `user.js` in profile directory
- ✅ Location: `%APPDATA%\Mozilla\Firefox\Profiles\<profile>\prefs.js`
- ⚠️ Challenge: Firefox may need profile lock file handling
- ⚠️ Challenge: Firefox must be closed during modification

### Key Technical Challenges:

1. **Browser Running State**: Browsers must be closed to modify their configuration files
2. **File Locking**: Browsers may lock their preference files while running
3. **Profile Detection**: Need to detect active user profiles (especially Firefox)
4. **Browser Version Compatibility**: Different browser versions may use different formats
5. **Windows Security**: Windows Defender and antivirus may flag registry/file modifications
6. **User Consent**: Browsers may prompt users to confirm changes

### Success Rate Estimate:
- **Chrome**: 85-90% success rate (if browser is closed)
- **Edge**: 80-85% success rate (if browser is closed)
- **Firefox**: 75-80% success rate (profile detection complexity)

---

## 2. PERMISSIONS REQUIRED

### Required Permissions:

#### 1. **Administrator/Elevated Privileges** (CRITICAL)
- **Why**: Need to modify user profile directories and potentially registry
- **How**: Installer must request UAC elevation
- **Implementation**: Use manifest file with `requireAdministrator`

#### 2. **File System Access**
- **Read/Write access** to:
  - `%LOCALAPPDATA%\Google\Chrome\User Data\Default\Preferences`
  - `%LOCALAPPDATA%\Microsoft\Edge\User Data\Default\Preferences`
  - `%APPDATA%\Mozilla\Firefox\Profiles\*\prefs.js`
- **Why**: Browser settings are stored in user profile directories

#### 3. **Registry Access** (Optional but Recommended)
- **Read/Write** to:
  - `HKEY_CURRENT_USER\Software\Google\Chrome\PreferenceMACs`
  - `HKEY_CURRENT_USER\Software\Microsoft\Edge\PreferenceMACs`
  - `HKEY_LOCAL_MACHINE\SOFTWARE\Policies\...` (for enterprise policies)
- **Why**: Some browsers validate settings via registry checksums

#### 4. **Process Management**
- **Query running processes**: To check if browsers are running
- **Terminate processes** (optional): To close browsers before modification
- **Why**: Browsers lock their preference files when running

### Permission Request Flow:
```
1. User double-clicks EXE
2. Windows UAC prompt appears → User must click "Yes"
3. Installer runs with admin privileges
4. Installer checks for running browsers
5. Installer modifies browser configuration files
6. Installation completes
```

---

## 3. TECHNOLOGY STACK

### Recommended Stack: **C# (.NET Framework 4.8 or .NET 6+)**

#### Why C#?
- ✅ Native Windows integration
- ✅ Easy registry and file system access
- ✅ Good UAC/elevation handling
- ✅ Can create single EXE with all dependencies
- ✅ Strong JSON parsing (for Chrome/Edge Preferences)
- ✅ Good error handling and logging

### Alternative Stacks:

#### Option 2: **Python + PyInstaller**
- ✅ Cross-platform development
- ✅ Easy JSON manipulation
- ⚠️ Larger EXE size
- ⚠️ May be flagged by antivirus more often

#### Option 3: **C++ with NSIS/Inno Setup**
- ✅ Smallest EXE size
- ✅ Fast execution
- ⚠️ More complex development
- ⚠️ Manual JSON parsing required

### Recommended Tools & Libraries:

#### Core Development:
- **Language**: C# (.NET 6 or .NET Framework 4.8)
- **IDE**: Visual Studio 2022 (Community Edition is free)
- **JSON Library**: `Newtonsoft.Json` or `System.Text.Json` (built-in .NET 6+)

#### Installer Creation:
- **Option A**: Single EXE (self-contained) - No separate installer needed
- **Option B**: Inno Setup - Professional installer with UAC support
- **Option C**: NSIS - Lightweight installer

#### Additional Libraries:
- **Process Management**: `System.Diagnostics.Process` (built-in)
- **File I/O**: `System.IO` (built-in)
- **Registry Access**: `Microsoft.Win32.Registry` (built-in)

### Project Structure:
```
WindowsSearchEngine/
├── SearchEngineChanger/
│   ├── Program.cs              # Main entry point
│   ├── BrowserConfigurator.cs  # Core logic for each browser
│   ├── ChromeConfigurator.cs
│   ├── EdgeConfigurator.cs
│   ├── FirefoxConfigurator.cs
│   ├── ProcessHelper.cs        # Browser process management
│   └── Logger.cs               # Logging utility
├── app.manifest                # UAC elevation manifest
└── README.md
```

---

## 4. DEVELOPMENT PLAN

### Phase 1: Research & Setup (Days 1-2)

#### Tasks:
1. **Environment Setup**
   - Install Visual Studio 2022
   - Create new C# Console Application or Windows Forms project
   - Configure project for single EXE output

2. **Browser Configuration Research**
   - Document exact file locations for each browser
   - Understand JSON structure of Chrome/Edge Preferences
   - Understand Firefox prefs.js format
   - Test manual modifications to verify approach

3. **Create Test Environment**
   - Install Chrome, Edge, Firefox on test machine
   - Create test profiles
   - Document current search engine settings format

### Phase 2: Core Development (Days 3-5)

#### Task 2.1: Browser Detection Module
- [ ] Detect installed browsers
- [ ] Check if browsers are running
- [ ] Handle browser process termination (with user consent)
- [ ] Locate browser profile directories

#### Task 2.2: Chrome Configuration Module
- [ ] Read Chrome Preferences JSON file
- [ ] Parse and understand structure
- [ ] Modify `default_search_provider_data` section
- [ ] Update search engine list
- [ ] Handle JSON formatting and validation
- [ ] Test with different Chrome versions

#### Task 2.3: Edge Configuration Module
- [ ] Read Edge Preferences JSON file
- [ ] Apply same logic as Chrome (Chromium-based)
- [ ] Handle Edge-specific differences
- [ ] Test with different Edge versions

#### Task 2.4: Firefox Configuration Module
- [ ] Detect Firefox profiles (profiles.ini)
- [ ] Read prefs.js file
- [ ] Modify `browser.search.defaultenginename` or `browser.search.selectedEngine`
- [ ] Add custom search engine if needed
- [ ] Handle Firefox profile lock files
- [ ] Test with different Firefox versions

#### Task 2.5: Main Orchestrator
- [ ] Coordinate browser detection
- [ ] Handle browser closure prompts
- [ ] Execute configuration for each browser
- [ ] Error handling and rollback
- [ ] Logging functionality

### Phase 3: User Experience (Days 6-7)

#### Task 3.1: User Interface
- [ ] Simple GUI or console interface
- [ ] Display domain being configured
- [ ] Show progress for each browser
- [ ] Display success/failure status
- [ ] Option to skip browsers

#### Task 3.2: UAC Integration
- [ ] Add app.manifest for elevation
- [ ] Test UAC prompt behavior
- [ ] Handle elevation denial gracefully

#### Task 3.3: Error Handling
- [ ] Handle missing browsers gracefully
- [ ] Handle locked files
- [ ] Handle permission errors
- [ ] Provide meaningful error messages
- [ ] Log all operations

### Phase 4: Testing & Refinement (Days 8-10)

#### Task 4.1: Functional Testing
- [ ] Test on clean Windows 10 installation
- [ ] Test on clean Windows 11 installation
- [ ] Test with all browsers installed
- [ ] Test with only some browsers installed
- [ ] Test with browsers running
- [ ] Test with browsers closed
- [ ] Verify search engine changes persist after browser restart

#### Task 4.2: Edge Case Testing
- [ ] Multiple Chrome profiles
- [ ] Multiple Firefox profiles
- [ ] Corporate/managed browser policies
- [ ] Antivirus interference
- [ ] Insufficient permissions
- [ ] Corrupted browser profiles

#### Task 4.3: Compatibility Testing
- [ ] Chrome latest version
- [ ] Chrome older versions (last 2-3 major versions)
- [ ] Edge latest version
- [ ] Edge older versions
- [ ] Firefox latest version
- [ ] Firefox older versions (last 2-3 major versions)

### Phase 5: Packaging & Distribution (Days 11-12)

#### Task 5.1: EXE Creation
- [ ] Configure project for single-file EXE
- [ ] Test EXE on clean machine
- [ ] Verify no external dependencies needed
- [ ] Optimize EXE size

#### Task 5.2: Code Signing (Recommended)
- [ ] Obtain code signing certificate (if available)
- [ ] Sign the EXE
- [ ] Reduces antivirus false positives

#### Task 5.3: Documentation
- [ ] Create user documentation
- [ ] Document technical implementation
- [ ] Create troubleshooting guide

### Phase 6: Security & Compliance (Ongoing)

#### Considerations:
- [ ] Ensure installer is not flagged as malware
- [ ] Implement clear user consent mechanism
- [ ] Add uninstaller option (if needed)
- [ ] Consider adding option to revert changes
- [ ] Test with Windows Defender
- [ ] Test with common antivirus software

---

## TECHNICAL IMPLEMENTATION DETAILS

### Chrome/Edge Search Engine Configuration

**File Location:**
```
%LOCALAPPDATA%\Google\Chrome\User Data\Default\Preferences
%LOCALAPPDATA%\Microsoft\Edge\User Data\Default\Preferences
```

**JSON Structure to Modify:**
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

### Firefox Search Engine Configuration

**File Location:**
```
%APPDATA%\Mozilla\Firefox\Profiles\<profile-id>\prefs.js
```

**Configuration to Add:**
```javascript
user_pref("browser.search.defaultenginename", "yahoo");
user_pref("browser.search.selectedEngine", "yahoo");
```

**Note**: May need to add search engine definition to `search.json.mozlz4` file as well.

---

## RISK ASSESSMENT

### High Risk Areas:
1. **Browser Updates**: Browser updates may change configuration file formats
2. **Antivirus False Positives**: Modifying browser settings may trigger security warnings
3. **User Trust**: Automatically changing browser settings may be perceived as malware
4. **Windows Security**: Windows may block registry/file modifications

### Mitigation Strategies:
1. **Version Detection**: Check browser versions and adapt accordingly
2. **Code Signing**: Sign the EXE to reduce false positives
3. **Clear Communication**: Inform users what the installer does
4. **Graceful Degradation**: Handle failures without breaking user's system

---

## SUCCESS CRITERIA

The solution is successful if:
- ✅ EXE installs without errors
- ✅ Automatically detects installed browsers
- ✅ Successfully modifies Chrome default search engine (when closed)
- ✅ Successfully modifies Edge default search engine (when closed)
- ✅ Successfully modifies Firefox default search engine (when closed)
- ✅ Changes persist after browser restart
- ✅ Works on Windows 10 and Windows 11
- ✅ Handles missing browsers gracefully
- ✅ Provides clear feedback to user

---

## ESTIMATED TIMELINE

- **Minimum Viable Product (MVP)**: 8-10 days
- **Production Ready**: 12-15 days
- **With Extensive Testing**: 15-20 days

---

## NEXT STEPS

1. Review and approve this feasibility analysis
2. Set up development environment
3. Begin Phase 1: Research & Setup
4. Create initial project structure
5. Start with Chrome implementation (simplest case)

