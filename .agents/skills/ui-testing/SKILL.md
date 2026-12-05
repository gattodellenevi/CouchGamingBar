---
name: ui-testing
description: Automated UI testing and visual verification workflow for CouchGamingBar (GamingWidget.xaml) using FlaUI UIA3, standalone UWP protocol launch (couchgamingbar:), and screenshot inspection. Use whenever making UI/XAML changes or verifying layout, navigation, and controls.
---

# Automated UI Testing & Visual Verification (`CouchGamingBar.UITests`)

`CouchGamingBar` supports launching `GamingWidget.xaml` as a regular standalone UWP window via the `couchgamingbar:` protocol (`App.xaml.cs -> LaunchStandaloneApp()`), allowing full Windows UI Automation (UIA3) testing and screenshot capture without fighting the Xbox Game Bar overlay (`GameBar.exe`).

## Test Project & Runner
* **Test project**: `Samples/CouchGamingBar.UITests/CouchGamingBar.UITests.csproj` (`FlaUI.UIA3` + `Nefarius.ViGEm.Client` + `xUnit`, `net8.0-windows`)
* **Core UI & visual tests**: `Samples/CouchGamingBar.UITests/GamingWidgetUiTests.cs`
* **Virtual Xbox 360 gamepad tests**: `Samples/CouchGamingBar.UITests/GamepadNavigationTests.cs` (uses `VirtualXbox360Gamepad.cs` via ViGEmBus — plugs in only during the test class and disconnects immediately on dispose)
* **Runner script**: `Samples/Run-UITests.ps1`
* **Screenshots & UIA tree dumps**: Written to `TestResults/UI/` (gitignored).

## Standard Verification Loop

Follow this loop whenever modifying `GamingWidget.xaml`, `GamingWidget.xaml.cs`, or widget styling/navigation:

1. **Build the UI & test projects** (can run inside the sandbox):
   * Build `Samples/CouchGamingBar.UITests/CouchGamingBar.UITests.csproj` with `dotnet build`.
   * If XAML or UWP code changed, build the UWP package layout with MSBuild (`Samples/Run-UITests.ps1 -Build` or `msbuild Samples\CouchGamingBar.sln /t:CouchGamingBarPackage /p:Configuration=Debug /p:Platform=x64`).

2. **Deploy loose layout & execute UI tests** (requires interactive desktop access, so run outside the sandbox when needed):
   * After UWP code/XAML changes:
     ```powershell
     .\Samples\Run-UITests.ps1 -Register
     ```
   * When testing the already-installed/registered build (no UWP rebuild needed):
     ```powershell
     .\Samples\Run-UITests.ps1
     ```
   * Targeted test runs:
     ```powershell
     .\Samples\Run-UITests.ps1 -Filter "AllVisibleTabs"
     .\Samples\Run-UITests.ps1 -Filter "Category=Gamepad"
     ```

3. **Visually inspect captured screenshots**:
   * After `Run-UITests.ps1` completes, read the generated PNGs in `TestResults/UI/` (`01_QuickAccess.png` … `06_GpuConfig.png`, plus `07_GamepadFocus_QuickAccess.png` and `08_GamepadModal_ShortcutEditor.png` from gamepad tests) using `read_file`.
   * Check for:
     * Clipped or overlapping text/controls
     * Fluent 2 card padding, corner radii, and border alignment
     * Proper `LT`/`RT` trigger pill badges (never `LB`/`RB`)
     * Clear contrast and clean spacing across sections
   * Optionally inspect `TestResults/UI/ui-tree-QuickAccess.txt` to check element `AutomationId`s and bounding rectangles.

## Troubleshooting
* **UIA sees 0 desktop windows**: Windows UI Automation (`FlaUI.UIA3`) requires an unlocked, interactive desktop session (`WinSta0\Default`). If a headless/isolated CLI runner reports 0 desktop windows, run `.\Samples\Run-UITests.ps1` directly in a normal Windows Terminal / PowerShell on your desktop, then ask Antigravity to inspect the resulting PNGs and UIA tree dump in `TestResults/UI/`.
* **Window fails to open**: Verify `Zanchisoft.CouchGamingBar` is registered (`Get-AppxPackage *CouchGamingBar*`) or run `.\Samples\Run-UITests.ps1 -Build -Register`.
* **Keeping the window open**: Pass `-KeepOpen` (or set `COUCHGAMINGBAR_UITEST_KEEP_OPEN=1`) when debugging interactively.

## Writing & Extending UI Tests
* In UWP XAML, `x:Name` automatically maps to the UIA `AutomationId`. Never rename existing `x:Name` controls in `GamingWidget.xaml` without updating both code-behind and `GamingWidgetUiTests.cs`.
* Keep UI tests sequential (`xunit.runner.json` sets `parallelizeTestCollections: false`) since tests share a single desktop window.
* When adding a new UI section, toggle, slider, or flyout, add a test in `GamingWidgetUiTests.cs` that navigates to it, asserts visibility/state, and captures a screenshot for visual review.
* Pass `-KeepOpen` (or set `COUCHGAMINGBAR_UITEST_KEEP_OPEN=1`) when debugging a test interactively so the standalone window stays open after the run.
