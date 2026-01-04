
# Implementation Guide – **Phase 1: Unsigned Build**

> **Goal**  
> Produce a single‑file EXE that, when run **as administrator**, silently sets your domain (e.g. `https://search.yahoo.com`) as the default search engine in **Chrome, Edge, and Firefox** on every supported Windows edition, **without code‑signing yet**.  
> All rollback, logging, multi‑profile handling, and official‑policy techniques are included so you can test every edge‑case VM before moving on to Part 2 (code‑signing).

---

## 0. High‑Level Architecture

| Layer | Responsibility |
|-------|----------------|
| **Bootstrap EXE** | UAC prompt → close browsers → write *policy* keys/files → JSON fallback if policy unsupported → back‑up originals → log to file + Event Log → show summary dialog. |
| **Helpers** | Registry writer, file copy, browser process helper, backup/restore utility, logger, OS‑bitness detector. |
| **Browser modules** | `ChromeModule`, `EdgeModule`, `FirefoxModule` – each exposes `Configure()`, `Restore()`, `IsInstalled()`. |
| **Config** | Single `SearchEngineConfig` object (domain, URL templates, icon, policy names). |
| **Backup store** | `%PROGRAMDATA%\SearchEngineChanger\backup‑{timestamp}.json` (original prefs / registry). |

---

## 1. Toolchain & Prerequisites

1. **Visual Studio 2022 Community**  
   *Workloads:* **.NET 6 desktop**, **C++ v142 build tools** (needed for WiX in Phase 2)
2. **.NET 6 SDK** (`dotnet --version` ⇒ `6.x`)
3. **Windows 10 22H2** and **Windows 11 23H2** test VMs (x64 & x86)
4. *Optional:* Firefox / Chrome / Edge offline installers for snapshot testing.

---

## 2. Project Creation

```
Solution: SearchEngineChanger.sln
└── SearchEngineChanger (Win‑Forms EXE, .NET 6.0‑windows)
    ├── app.manifest
    ├── BrowserModules    │   ├── ChromeModule.cs
    │   ├── EdgeModule.cs
    │   └── FirefoxModule.cs
    ├── Helpers    │   ├── RegistryHelper.cs
    │   ├── FileHelper.cs
    │   ├── ProcessHelper.cs
    │   ├── BackupHelper.cs
    │   └── Logger.cs
    ├── Models    │   └── SearchEngineConfig.cs
    ├── Program.cs
    └── SearchEngineChanger.csproj
```

* **Output type:** `WinExe`  
* **TargetFramework:** `net6.0-windows`  
* **UseWindowsForms:** `true` (for MessageBox)  
* **SelfContained:** `true`  
* **PublishSingleFile:** `true`  
* **RuntimeIdentifier:** `win-x64` (build a `win-x86` variant later).

### `app.manifest`

```xml
<requestedExecutionLevel level="requireAdministrator" uiAccess="false"/>
```

---

## 3. Shared Helpers

### 3.1 Logger

Writes both to a rolling file **and** Windows Event Log.

```csharp
public static class Logger
{
    private static readonly string LogDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                     "SearchEngineChanger");
    private static readonly string FilePath = Path.Combine(LogDir, "installer.log");

    static Logger()
    {
        Directory.CreateDirectory(LogDir);
        if (!EventLog.SourceExists("SearchEngineChanger"))
            EventLog.CreateEventSource("SearchEngineChanger", "Application");
    }

    public static void Info(string m)
    {
        File.AppendAllText(FilePath, $"[I] {DateTime.Now:u} {m}\n");
        EventLog.WriteEntry("SearchEngineChanger", m, EventLogEntryType.Information);
    }

    public static void Error(string m, Exception ex)
    {
        File.AppendAllText(FilePath, $"[E] {DateTime.Now:u} {m}: {ex}\n");
        EventLog.WriteEntry("SearchEngineChanger", $"{m}: {ex}",
                            EventLogEntryType.Error);
    }
}
```

### 3.2 RegistryHelper

```csharp
public static class RegistryHelper
{
    public static void WriteString(RegistryHive hive, string subKey,
                                   string name, string value)
    {
        using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var key = baseKey.CreateSubKey(subKey, true);
        key.SetValue(name, value, RegistryValueKind.String);
    }

    public static void WriteDword(RegistryHive hive, string subKey,
                                  string name, int value)
    {
        using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var key = baseKey.CreateSubKey(subKey, true);
        key.SetValue(name, value, RegistryValueKind.DWord);
    }
}
```

### 3.3 BackupHelper

Serialises original registry values & files into one JSON (implementation left to you).

---

## 4. Browser Modules

### 4.1 `SearchEngineConfig`

```csharp
public record SearchEngineConfig
(
    string Domain,
    string DisplayName,
    string Keyword,
    string SearchUrl,
    string SuggestUrl,
    string IconUrl
);
```

Create a single instance:

```csharp
var cfg = new SearchEngineConfig(
    Domain       : "search.yahoo.com",
    DisplayName  : "Yahoo",
    Keyword      : "yahoo.com",
    SearchUrl    : "https://search.yahoo.com/search?p={searchTerms}",
    SuggestUrl   : "https://search.yahoo.com/sugg/ie?output=fxjson&command={searchTerms}",
    IconUrl      : "https://search.yahoo.com/favicon.ico"
);
```

### 4.2 Chromium‑Based Browsers (Chrome & Edge)

Preferred method – **Policies**:

```csharp
public static class ChromiumModule
{
    private const string ChromePath = @"Software\Policies\Google\Chrome";
    private const string EdgePath   = @"Software\Policies\Microsoft\Edge";

    public static bool Configure(string product, SearchEngineConfig cfg)
    {
        var subKey = product == "chrome" ? ChromePath : EdgePath;
        try
        {
            BackupHelper.BackupRegistry(RegistryHive.CurrentUser, subKey);

            RegistryHelper.WriteDword (RegistryHive.CurrentUser,
                                       subKey, "DefaultSearchProviderEnabled", 1);
            RegistryHelper.WriteString(RegistryHive.CurrentUser,
                                       subKey, "DefaultSearchProviderName",      cfg.DisplayName);
            RegistryHelper.WriteString(RegistryHive.CurrentUser,
                                       subKey, "DefaultSearchProviderKeyword",   cfg.Keyword);
            RegistryHelper.WriteString(RegistryHive.CurrentUser,
                                       subKey, "DefaultSearchProviderSearchURL", cfg.SearchUrl);
            RegistryHelper.WriteString(RegistryHive.CurrentUser,
                                       subKey, "DefaultSearchProviderSuggestURL",cfg.SuggestUrl);
            RegistryHelper.WriteString(RegistryHive.CurrentUser,
                                       subKey, "DefaultSearchProviderIconURL",   cfg.IconUrl);

            Logger.Info($"{product}: policy keys written");
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error($"{product}: policy write failed", ex);
            return false;
        }
    }
}
```

*Optional:* JSON fallback for pre‑policy Chrome versions – enumerate every profile directory and patch `Preferences`.

### 4.3 Firefox Module

Copy `policies.json` into the installation’s `distribution` folder:

```csharp
public static class FirefoxModule
{
    public static bool Configure(SearchEngineConfig cfg)
    {
        try
        {
            var exePath = Registry.GetValue(
                @"HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\App Paths\firefox.exe",
                "", null) as string;
            if (exePath is null) return false;

            var distDir = Path.Combine(Path.GetDirectoryName(exePath)!, "distribution");
            Directory.CreateDirectory(distDir);
            BackupHelper.BackupDirectory(distDir);

            var json = $@"{{
  ""policies"": {{
    ""SearchEngines"": {{
      ""Add"": [{{
        ""Name"": ""{cfg.DisplayName}"",
        ""Alias"": ""{cfg.Keyword}"",
        ""Description"": ""{cfg.DisplayName} Search"",
        ""Method"": ""GET"",
        ""TemplateURL"": ""{cfg.SearchUrl.Replace("{searchTerms}", "%SEARCH%")}"",
        ""SuggestURL"": ""{cfg.SuggestUrl.Replace("{searchTerms}", "%SEARCH%")}""
      }}],
      ""Default"": ""{cfg.DisplayName}""
    }},
    ""SearchDefault"": ""{cfg.DisplayName}""
  }}
}}";
            File.WriteAllText(Path.Combine(distDir, "policies.json"), json,
                              Encoding.UTF8);
            Logger.Info("Firefox: policies.json written");
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error("Firefox: configuration failed", ex);
            return false;
        }
    }
}
```

---

## 5. Main Program Flow (`Program.cs`)

1. Confirm **administrator** privileges.  
2. Detect running `chrome`, `msedge`, `firefox`; prompt to close.  
3. Call `ChromiumModule.Configure("chrome", cfg)` / `"edge"`.  
4. Call `FirefoxModule.Configure(cfg)`.  
5. Log & display result, exit `0` on at least one success.

---

## 6. `csproj` Single‑File Publish

```xml
<PropertyGroup>
  <OutputType>WinExe</OutputType>
  <TargetFramework>net6.0-windows</TargetFramework>
  <UseWindowsForms>true</UseWindowsForms>

  <PublishSingleFile>true</PublishSingleFile>
  <SelfContained>true</SelfContained>
  <RuntimeIdentifier>win-x64</RuntimeIdentifier>
  <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
  <TrimMode>link</TrimMode>
</PropertyGroup>
```

Build a second profile with `RuntimeIdentifier` = `win-x86` for 32‑bit Windows.

---

## 7. Build & Test Matrix

| VM | Browsers | Expected outcome |
|----|----------|------------------|
| **Win 10 x64 22H2** | Latest Chrome, Edge, Firefox | Policies applied |
| **Win 10 x86 22H2** | Latest 32‑bit builds | Works with x86 build |
| **Win 11 23H2** | All browsers | Works |
| **Win 10 + Chrome 71** | (policy unsupported) | JSON fallback works |

Automated smoke‑test:

```powershell
Start-Process -Wait -FilePath ".\SearchEngineChanger.exe" -Verb RunAs
```

---

## 8. Uninstall / Restore for QA

`SearchEngineChanger.exe --restore`  
* Deletes policy keys  
* Restores backed‑up files / registry

---

## 9. What’s Next (Phase 2 preview)

* **Code‑sign** installer & payload.  
* Package with WiX / Inno Setup for Add‑Remove‑Programs entry.  
* (Optional) EV certificate for SmartScreen reputation.

---

### ✅ Edge‑Case Checklist

- [ ] Multi‑profile Chrome/Edge handled  
- [ ] Browsers running → prompt & close  
- [ ] Survives browser auto‑update (policy method)  
- [ ] Full backup for restore  
- [ ] Logs to `%PROGRAMDATA%` **and** Event Log  
- [ ] x64 & x86 builds tested  
- [ ] No unsigned DLLs dynamically loaded (single‑file publish)

Once every box is green in your VM tests, move on to **Phase 2: Code‑Signing**.
