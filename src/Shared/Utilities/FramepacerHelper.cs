using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Shared.Utilities
{
    public static class FramepacerHelper
    {
        public const string FRAMEPACER_FILE_NAME = "framepacer";
        public const string FRAMEPACER_STEAM_APP_ID = "4874400";
        public const string FRAMEPACER_RESTORE_EVENT_NAME = @"Local\Framepacer_Restore_Event";

        private static Process _cachedProcess;
        private static DateTime _lastProcessCheckTime = DateTime.MinValue;
        private static string _cachedInstallDir;
        private static DateTime _lastInstallCheckTime = DateTime.MinValue;

        public static Process GetProcess()
        {
            if (_cachedProcess != null)
            {
                try
                {
                    if (!_cachedProcess.HasExited)
                    {
                        return _cachedProcess;
                    }
                }
                catch { }

                try { _cachedProcess.Dispose(); } catch { }
                _cachedProcess = null;
            }

            var now = DateTime.UtcNow;
            if ((now - _lastProcessCheckTime).TotalMilliseconds < 1500)
            {
                return _cachedProcess;
            }
            _lastProcessCheckTime = now;

            try
            {
                var processes = Process.GetProcessesByName(FRAMEPACER_FILE_NAME);
                if (processes.Length > 0)
                {
                    _cachedProcess = processes[0];
                    for (int i = 1; i < processes.Length; i++)
                    {
                        try { processes[i].Dispose(); } catch { }
                    }
                    return _cachedProcess;
                }
            }
            catch { }

            return null;
        }

        public static bool IsRunning()
        {
            var p = GetProcess();
            if (p == null) return false;
            try
            {
                return (DateTime.Now - p.StartTime).TotalSeconds >= 1.0f;
            }
            catch
            {
                return true;
            }
        }

        public static bool IsInstalled(out string installDir)
        {
            if (!string.IsNullOrEmpty(_cachedInstallDir) && Directory.Exists(_cachedInstallDir))
            {
                installDir = _cachedInstallDir;
                return true;
            }

            var proc = GetProcess();
            if (proc != null)
            {
                try
                {
                    var procPath = proc.MainModule?.FileName;
                    if (!string.IsNullOrEmpty(procPath) && File.Exists(procPath))
                    {
                        _cachedInstallDir = Path.GetDirectoryName(procPath);
                        installDir = _cachedInstallDir;
                        return true;
                    }
                }
                catch { }
            }

            if ((DateTime.UtcNow - _lastInstallCheckTime).TotalSeconds < 5.0 && !string.IsNullOrEmpty(_cachedInstallDir))
            {
                installDir = _cachedInstallDir;
                return true;
            }
            _lastInstallCheckTime = DateTime.UtcNow;

            // Check Steam App uninstall key in registry (both 64-bit and 32-bit views)
            string[] subKeys = {
                $@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Steam App {FRAMEPACER_STEAM_APP_ID}",
                $@"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Steam App {FRAMEPACER_STEAM_APP_ID}"
            };
            RegistryHive[] hives = { RegistryHive.LocalMachine, RegistryHive.CurrentUser };
            RegistryView[] views = { RegistryView.Registry64, RegistryView.Registry32, RegistryView.Default };

            foreach (var hive in hives)
            {
                foreach (var view in views)
                {
                    foreach (var subKey in subKeys)
                    {
                        try
                        {
                            using (var baseKey = RegistryKey.OpenBaseKey(hive, view))
                            using (var key = baseKey.OpenSubKey(subKey))
                            {
                                if (key != null)
                                {
                                    var val = key.GetValue("InstallLocation") as string;
                                    if (!string.IsNullOrEmpty(val) && Directory.Exists(val) && File.Exists(Path.Combine(val, $"{FRAMEPACER_FILE_NAME}.exe")))
                                    {
                                        _cachedInstallDir = val;
                                        installDir = _cachedInstallDir;
                                        return true;
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }

            // Check default common Steam library paths
            string[] defaultPaths = {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "common", "framepacer"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam", "steamapps", "common", "framepacer"),
                @"C:\Program Files (x86)\Steam\steamapps\common\framepacer",
                @"C:\Program Files\Steam\steamapps\common\framepacer",
                @"D:\SteamLibrary\steamapps\common\framepacer",
                @"E:\SteamLibrary\steamapps\common\framepacer"
            };

            foreach (var defaultPath in defaultPaths)
            {
                if (Directory.Exists(defaultPath) && File.Exists(Path.Combine(defaultPath, $"{FRAMEPACER_FILE_NAME}.exe")))
                {
                    _cachedInstallDir = defaultPath;
                    installDir = _cachedInstallDir;
                    return true;
                }
            }

            installDir = null;
            return false;
        }

        /// <summary>
        /// Returns -1 for Not Installed, 0 for Offline, 1 for Running.
        /// </summary>
        public static int GetStatus()
        {
            if (IsRunning())
            {
                return 1;
            }

            if (IsInstalled(out _))
            {
                return 0;
            }

            return -1;
        }

        public static bool TrySignalRestoreEvent()
        {
            try
            {
                if (EventWaitHandle.TryOpenExisting(FRAMEPACER_RESTORE_EVENT_NAME, out var restoreEvent))
                {
                    using (restoreEvent)
                    {
                        return restoreEvent.Set();
                    }
                }
            }
            catch { }

            return false;
        }

        public static bool Start()
        {
            return Start(false);
        }

        public static bool Start(bool allowReactivate)
        {
            if (!allowReactivate && IsRunning()) return true;

            try
            {
                if (IsInstalled(out string installDir))
                {
                    string exePath = Path.Combine(installDir, $"{FRAMEPACER_FILE_NAME}.exe");
                    if (File.Exists(exePath))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = exePath,
                            WorkingDirectory = installDir,
                            UseShellExecute = true
                        });
                        return true;
                    }
                }

                // Fallback to Steam URI
                Process.Start(new ProcessStartInfo($"steam://rungameid/{FRAMEPACER_STEAM_APP_ID}") { UseShellExecute = true });
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool Stop()
        {
            try
            {
                // Graceful close via taskkill
                var psi = new ProcessStartInfo
                {
                    FileName = "taskkill.exe",
                    Arguments = $"/IM {FRAMEPACER_FILE_NAME}.exe",
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                using (var p = Process.Start(psi))
                {
                    p?.WaitForExit(2000);
                }

                var remaining = Process.GetProcessesByName(FRAMEPACER_FILE_NAME);
                foreach (var r in remaining)
                {
                    try { r.Kill(); } catch { }
                    try { r.Dispose(); } catch { }
                }

                // Also terminate helper process framepacer32.exe if any
                var helperProcesses = Process.GetProcessesByName("framepacer32");
                foreach (var hp in helperProcesses)
                {
                    try { hp.Kill(); } catch { }
                    try { hp.Dispose(); } catch { }
                }

                _cachedProcess = null;
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
