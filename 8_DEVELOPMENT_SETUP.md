# Development Environment Setup Guide

## Required Software

### 1. Visual Studio 2022 (Primary IDE)

**Download**: https://visualstudio.microsoft.com/downloads/

**Version**: Visual Studio 2022 Community Edition (Free) or Professional/Enterprise

**Installation Steps**:
1. Download the Visual Studio Installer
2. Run the installer
3. Select **"Desktop development with C#"** workload
4. Under **Individual components**, ensure these are selected:
   - ✅ **.NET 6.0 SDK** (or latest .NET SDK)
   - ✅ **.NET Framework 4.8 SDK** (optional, for older Windows support)
   - ✅ **Windows Forms Designer** (for GUI development)
   - ✅ **Windows 10/11 SDK** (latest version)
   - ✅ **.NET Compiler Platform SDK**

**Verify Installation**:
```powershell
# Open PowerShell and run:
dotnet --version
# Should show: 6.0.x or higher
```

---

### 2. .NET 6.0 SDK (Standalone - if not included with VS)

**Download**: https://dotnet.microsoft.com/download/dotnet/6.0

**Installation**:
- Download and run the installer for your Windows version (x64)
- No additional configuration needed

**Verify Installation**:
```powershell
dotnet --version
dotnet --list-sdks
```

**Expected Output**:
```
6.0.xxx
```

---

### 3. Windows SDK (for signtool.exe - Code Signing)

**Download**: https://developer.microsoft.com/en-us/windows/downloads/windows-sdk/

**Installation**:
1. Download Windows 10/11 SDK
2. Run installer
3. Select **"Signing Tools for Desktop Apps"** component
4. Complete installation

**Location After Install**:
```
C:\Program Files (x86)\Windows Kits\10\bin\<version>\x64\signtool.exe
```

**Verify Installation**:
```powershell
& "C:\Program Files (x86)\Windows Kits\10\bin\10.0.22621.0\x64\signtool.exe"
# Should show signtool usage information
```

---

## Optional but Recommended Software

### 4. Git (Version Control)

**Download**: https://git-scm.com/download/win

**Why**: For version control and code management

**Installation**: 
- Download and run installer
- Use default settings (Git Bash, Windows Explorer integration)

**Verify Installation**:
```powershell
git --version
```

---

### 5. Windows Terminal (Better Terminal Experience)

**Download**: Microsoft Store or https://github.com/microsoft/terminal

**Why**: Better PowerShell/Command Prompt experience

**Installation**: Install from Microsoft Store (easiest)

---

### 6. Code Signing Certificate (For Production)

**When Needed**: After development, before distribution

**Providers**:
- DigiCert: https://www.digicert.com/
- Sectigo: https://sectigo.com/
- GlobalSign: https://www.globalsign.com/
- Certum: https://www.certum.eu/

**Cost**: $200-600/year depending on type

**Note**: Not needed during development, only for final EXE signing

---

## Testing Environment Setup

### 7. Virtual Machines (For Testing)

**Recommended VMs**:
- **Windows 10 22H2** (x64 and x86)
- **Windows 11 23H2** (x64)

**VM Software Options**:
- **Hyper-V** (Built into Windows Pro/Enterprise)
- **VMware Workstation Player** (Free): https://www.vmware.com/products/workstation-player.html
- **VirtualBox** (Free): https://www.virtualbox.org/

**Why**: Test on clean Windows installations without affecting your main system

---

### 8. Test Browsers

**Install on Test VMs**:
- **Google Chrome** (Latest): https://www.google.com/chrome/
- **Microsoft Edge** (Usually pre-installed on Windows 10/11)
- **Mozilla Firefox** (Latest): https://www.mozilla.org/firefox/

**Also Test**:
- Older Chrome versions (if possible)
- Multiple browser profiles

---

## Development Tools (Optional)

### 9. NuGet Package Manager

**Included with**: Visual Studio 2022

**Verify**: Should be available in Visual Studio under **Tools** → **NuGet Package Manager**

**Manual Install** (if needed): https://www.nuget.org/downloads

---

### 10. JSON Viewer Extension (VS Code - if using)

**If using VS Code instead of Visual Studio**:
- Install "JSON Tools" extension
- Install "C#" extension by Microsoft

---

## Quick Setup Checklist

### Minimum Required (Start Development)

- [ ] **Visual Studio 2022 Community** (with .NET desktop development workload)
- [ ] **.NET 6.0 SDK** (verify with `dotnet --version`)
- [ ] **Windows SDK** (for future code signing)

### Recommended (Better Development Experience)

- [ ] **Git** (version control)
- [ ] **Windows Terminal** (better terminal)
- [ ] **Virtual Machine** (for testing)
- [ ] **Test Browsers** (Chrome, Edge, Firefox on VM)

### Production Ready (After Development)

- [ ] **Code Signing Certificate** (for EXE signing)
- [ ] **Windows SDK** (signtool.exe for signing)

---

## Installation Order

### Step-by-Step Setup

1. **Install Visual Studio 2022**
   - This includes .NET SDK and most tools
   - Takes ~30-60 minutes

2. **Verify .NET SDK**
   ```powershell
   dotnet --version
   ```

3. **Install Windows SDK** (if not included)
   - For code signing tools

4. **Set Up Test Environment**
   - Create VM
   - Install test browsers

5. **Optional Tools**
   - Git, Windows Terminal, etc.

---

## System Requirements

### Minimum System Specs

- **OS**: Windows 10 64-bit (version 1903 or later) or Windows 11
- **RAM**: 8 GB (16 GB recommended)
- **Storage**: 20 GB free space (for Visual Studio + SDKs)
- **Processor**: 1.8 GHz or faster processor

### Recommended System Specs

- **OS**: Windows 11 64-bit
- **RAM**: 16 GB or more
- **Storage**: 50+ GB free space (for VMs and multiple projects)
- **Processor**: Multi-core processor (4+ cores)

---

## Verification Commands

### After Installation, Run These Commands:

```powershell
# Check .NET SDK
dotnet --version
dotnet --list-sdks

# Check Visual Studio (if installed)
# Open Visual Studio and check Help → About

# Check Windows SDK / signtool
& "C:\Program Files (x86)\Windows Kits\10\bin\10.0.22621.0\x64\signtool.exe"

# Check Git (if installed)
git --version

# Check PowerShell version (should be 5.1 or higher)
$PSVersionTable.PSVersion
```

---

## Troubleshooting

### Issue: "dotnet command not found"

**Solution**:
1. Restart your computer after .NET SDK installation
2. Check if .NET SDK is in PATH:
   ```powershell
   $env:PATH -split ';' | Select-String "dotnet"
   ```
3. Reinstall .NET SDK if needed

### Issue: "signtool.exe not found"

**Solution**:
1. Install Windows SDK
2. Check different version folders:
   ```powershell
   Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Recurse -Filter "signtool.exe"
   ```
3. Use the path found above

### Issue: Visual Studio missing workloads

**Solution**:
1. Open Visual Studio Installer
2. Click **Modify** on your Visual Studio installation
3. Select missing workloads/components
4. Click **Modify** to install

---

## Alternative: VS Code Setup (If Not Using Visual Studio)

### If You Prefer VS Code:

1. **Install VS Code**: https://code.visualstudio.com/
2. **Install Extensions**:
   - C# (by Microsoft)
   - .NET Extension Pack
   - NuGet Package Manager
3. **Install .NET SDK** (same as above)
4. **Install Windows SDK** (for signtool)

**Note**: Visual Studio is recommended for Windows Forms development, but VS Code works for console applications.

---

## Next Steps After Setup

1. **Create New Project**:
   - Open Visual Studio
   - Create new Windows Forms App or Console App
   - Select .NET 6.0 framework

2. **Test Installation**:
   - Create a simple "Hello World" app
   - Build and run it
   - Verify it works

3. **Start Development**:
   - Follow the implementation guide
   - Begin with project structure setup

---

## Summary

### Essential (Must Have):
✅ **Visual Studio 2022 Community** (Free)  
✅ **.NET 6.0 SDK**  
✅ **Windows SDK** (for code signing later)

### Recommended:
✅ **Git** (version control)  
✅ **Virtual Machine** (for testing)  
✅ **Test Browsers** (Chrome, Edge, Firefox)

### Optional:
✅ **Code Signing Certificate** (after development)  
✅ **Windows Terminal** (better UX)  
✅ **VS Code** (if you prefer it over Visual Studio)

---

**Total Installation Time**: ~1-2 hours (depending on internet speed)

**Total Disk Space**: ~15-20 GB (Visual Studio + SDKs + optional tools)

Once you have Visual Studio 2022 and .NET 6.0 SDK installed and verified, you're ready to start development!

