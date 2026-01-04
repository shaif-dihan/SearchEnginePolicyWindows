# 9. 2026 Note: Chrome/Edge “Policy is blocked” (Why it happens + What to do)

## Summary (the situation you hit)

On modern **Chrome** and **Microsoft Edge** builds (2026), you may see this on the policy pages:

- **Chrome** (`chrome://policy`): `DefaultSearchProviderEnabled` → **“This policy is blocked; its value will be ignored.”**
- **Edge** (`edge://policy`): `DefaultSearchProviderEnabled` → **“This policy is blocked, its value will be ignored.”**

When this happens, **the browser will not enforce the Default Search Provider policies**, even if your EXE writes the correct registry values under:

- `HKLM\Software\Policies\Google\Chrome`
- `HKLM\Software\Policies\Microsoft\Edge`

This is why “nothing changes” even though the registry keys exist.

## Why it happens (high-level)

Chrome/Edge treat “default search provider enforcement” as a **high-abuse surface** (commonly used by malware / unwanted software). In newer builds, the browser can **block** certain sensitive policies unless the environment is considered **properly managed** (enterprise/MDM) or the policy source is otherwise accepted.

In other words:

- Writing registry keys is **not enough** if the browser decides those keys are not coming from an allowed management context.

## How to confirm (required troubleshooting step)

1. Run `SearchEngineChanger.exe` as Administrator.
2. Restart the browser completely.
3. Check:
   - Chrome: `chrome://policy`
   - Edge: `edge://policy`
4. Look specifically at:
   - `DefaultSearchProviderEnabled`
5. If it says **blocked**, the policy method will not apply on that machine.

## What still works in 2026 (reliable paths)

### A) Managed-device enforcement (true “force”)

If your goal is to **force** the default search engine in Chrome/Edge, the reliable approach is:

- **Enterprise management** via one of:
  - **Active Directory / Group Policy (GPO)** with official ADMX templates
  - **MDM** (e.g., **Microsoft Intune / Entra ID** for Edge; Chrome enterprise management for Chrome)
  - **Chrome Enterprise / Browser Cloud Management (CBCM)** for Chrome

In these environments, the same policy names can become enforceable because the browser recognizes the device/browser as managed.

### B) Firefox (works without enterprise management)

Firefox enterprise policies via `distribution\policies.json` **can work on unmanaged machines**, and in this project we use that mechanism successfully.

## What does NOT reliably work in 2026 (and why)

### Direct Chromium profile edits (“Preferences” JSON)

Editing Chrome/Edge `Preferences` files is increasingly unreliable because:

- “Secure preferences” / integrity checks can revert or ignore external changes
- Browser sync can restore old values
- The browser may prompt to revert “settings changed by another program”

This project keeps JSON modification as a **best-effort fallback**, but it cannot be treated as a guaranteed “force” solution in 2026.

## Recommended product decisions

Pick one of these project directions:

### Option 1: Enterprise-targeted “force” tool (recommended for force)

- Treat Chrome/Edge as **managed deployment only**.
- Keep policy writing, plus add:
  - Strong validation/reporting (“policy blocked” detection)
  - Output guidance for IT admins (GPO/Intune/CBCM)
  - Optional packaging for managed rollouts

### Option 2: Consumer/unmanaged tool (no hard force for Chrome/Edge)

- Keep Firefox auto-config
- For Chrome/Edge:
  - Provide user-assisted flow (open settings page + instructions)
  - Optional extension-based approach (requires consent + install)

## Practical note

If you see “policy is blocked” on Chrome/Edge, **there is no legitimate local-registry trick** that will reliably override it. The correct solution is to use supported **management channels** or accept a user-assisted approach.


