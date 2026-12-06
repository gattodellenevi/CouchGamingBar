# Microsoft Store vs. GitHub Release Distributions

CouchGamingBar is distributed through two channels: the **Microsoft Store** and **GitHub Releases** (sideloaded package).

Both distributions are built from the **exact same `Release` codebase and binaries**—there are no feature splits, no kernel-mode hardware monitoring drivers (`LibreHardwareMonitorLib` / `WinRing0` have been permanently removed), and no Windows Defender vulnerable-driver warnings in either version.

The only differences are **how the app is installed/updated** and **how the background helper is elevated at logon**.

---

## Comparison Matrix

| Aspect | GitHub Release (Sideloaded) | Microsoft Store |
| :--- | :--- | :--- |
| **Application Binaries & Features** | Identical (`Release` build) | Identical (`Release` build) |
| **Hardware Telemetry Provider** | **Native Windows APIs & GPU Vendor SDKs** (`WindowsHardwareProvider`: Windows Performance Counters, NVAPI, AMD ADLX) | **Native Windows APIs & GPU Vendor SDKs** (`WindowsHardwareProvider`: Windows Performance Counters, NVAPI, AMD ADLX) |
| **Kernel Drivers / Defender Alerts** | None | None |
| **Default Helper Privilege** | **Always Elevated** at logon via Windows Task Scheduler (`-RunLevel Highest`), configured automatically by `Install.cmd` | **Standard User (`asInvoker`)** by default; optional in-app **"Restart as Administrator"** action stages and elevates on demand |
| **Installation Method** | Download ZIP and double-click `Install.cmd` (imports local `.cer`, installs dependencies + `.msixbundle`, stages helper to `%LOCALAPPDATA%\CouchGamingBarHelper`, registers elevated Task Scheduler logon task) | 1-click install directly from the Microsoft Store |
| **Security Certificate** | One-time local import of self-signed `.cer` certificate handled automatically by `Install.cmd` | Pre-trusted automatically via Microsoft Store signing |
| **Updates** | Download and run `Install.cmd` from a new GitHub Release | Automatic background updates via Microsoft Store |

---

## Why Maintain Both Distribution Channels?

### 1. Automatic Elevated Startup on GitHub
Modifying RTSS frame limits when RTSS runs elevated, adjusting certain Windows power scheme parameters, and interacting with elevated games require Administrator privileges.
- The **GitHub Release** includes `Install.cmd` and [`Register-AutostartTask.ps1`](scripts/Register-AutostartTask.ps1), which automatically stage `CouchGamingBarHelper` into `%LOCALAPPDATA%\CouchGamingBarHelper` and register an interactive Task Scheduler logon task with `-RunLevel Highest`—so the helper always starts elevated with zero UAC prompts.
- The **Microsoft Store** package ships without restricted elevation capabilities (`allowElevation` omitted, `asInvoker` manifest) to comply with Store certification policies. Users can still elevate on demand from inside the widget via **Restart as Administrator**, or manually configure Task Scheduler.

### 2. Convenience vs. Zero-Friction Elevation
- **Choose Microsoft Store** if you want effortless 1-click installation, Store-signed trust, and automatic background updates.
- **Choose GitHub Release** if you want `Install.cmd` to automatically set up permanent elevated autostart for the background helper out of the box.
