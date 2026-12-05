<#
.SYNOPSIS
    Builds (optional), loose-registers (optional), and runs the automated FlaUI UI test suite
    against Couch Gaming Bar in standalone UWP window mode (couchgamingbar:).

.EXAMPLE
    .\Samples\Run-UITests.ps1
    Runs the UI tests against the currently installed/registered Couch Gaming Bar package.

.EXAMPLE
    .\Samples\Run-UITests.ps1 -Build -Register
    Builds Debug|x64 via MSBuild, registers the loose AppX layout, and runs the UI tests.

.EXAMPLE
    .\Samples\Run-UITests.ps1 -Filter "AllVisibleTabs" -KeepOpen
    Runs only the screenshot-capturing tab test and leaves the app window open.
#>
[CmdletBinding()]
param(
    [switch]$Build,
    [switch]$Register,
    [ValidateSet("Debug", "Release", "Store")]
    [string]$Configuration = "Debug",
    [ValidateSet("x64", "x86")]
    [string]$Platform = "x64",
    [string]$Filter = "",
    [string]$ScreenshotDir = "",
    [switch]$KeepOpen
)

$ErrorActionPreference = "Stop"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$solutionPath = Join-Path $PSScriptRoot "CouchGamingBar.sln"
$testProjectPath = Join-Path $PSScriptRoot "CouchGamingBar.UITests\CouchGamingBar.UITests.csproj"
$appxManifestPath = Join-Path $PSScriptRoot "CouchGamingBarPackage\bin\$Platform\$Configuration\AppX\AppxManifest.xml"

if ([string]::IsNullOrWhiteSpace($ScreenshotDir)) {
    $ScreenshotDir = Join-Path $repoRoot "TestResults\UI"
}

function Find-MSBuild {
    $cmd = Get-Command msbuild.exe -ErrorAction SilentlyContinue
    if ($cmd) {
        return $cmd.Source
    }

    $vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
        if ($found -and (Test-Path $found)) {
            return $found
        }
    }

    throw "MSBuild.exe was not found. Install Visual Studio with UWP / .NET desktop workloads or run from a Developer PowerShell."
}

if ($Build) {
    $msbuild = Find-MSBuild
    Write-Host "=== Building CouchGamingBarPackage ($Configuration|$Platform) ===" -ForegroundColor Cyan
    Write-Host "Using MSBuild: $msbuild"
    & $msbuild $solutionPath /t:CouchGamingBarPackage /p:Configuration=$Configuration /p:Platform=$Platform /m /v:minimal
    if ($LASTEXITCODE -ne 0) {
        throw "MSBuild failed with exit code $LASTEXITCODE."
    }
}

if ($Register) {
    if (-not (Test-Path $appxManifestPath)) {
        throw "Loose AppxManifest.xml not found at '$appxManifestPath'. Run with -Build first (or check Configuration/Platform)."
    }

    Write-Host "=== Registering loose AppX layout ===" -ForegroundColor Cyan
    Write-Host "Manifest: $appxManifestPath"
    Add-AppxPackage -Register $appxManifestPath -ForceApplicationShutdown
}

Write-Host "=== Running CouchGamingBar FlaUI UI Tests ===" -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $ScreenshotDir | Out-Null

$prevScreenshotEnv = $env:COUCHGAMINGBAR_UITEST_SCREENSHOT_DIR
$prevKeepOpenEnv = $env:COUCHGAMINGBAR_UITEST_KEEP_OPEN
try {
    $env:COUCHGAMINGBAR_UITEST_SCREENSHOT_DIR = $ScreenshotDir
    $env:COUCHGAMINGBAR_UITEST_KEEP_OPEN = if ($KeepOpen) { "1" } else { "0" }

    $testArgs = @("test", $testProjectPath, "--verbosity", "normal")
    if (-not [string]::IsNullOrWhiteSpace($Filter)) {
        $testArgs += @("--filter", $Filter)
    }

    & dotnet @testArgs
    $testExit = $LASTEXITCODE
}
finally {
    $env:COUCHGAMINGBAR_UITEST_SCREENSHOT_DIR = $prevScreenshotEnv
    $env:COUCHGAMINGBAR_UITEST_KEEP_OPEN = $prevKeepOpenEnv
}

Write-Host ""
Write-Host "=== Captured Artifacts ($ScreenshotDir) ===" -ForegroundColor Cyan
Get-ChildItem -Path $ScreenshotDir -ErrorAction SilentlyContinue | Sort-Object Name | ForEach-Object {
    Write-Host "  $($_.FullName)"
}

if ($testExit -ne 0) {
    exit $testExit
}
