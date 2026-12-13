using Shared.Data;
using Shared.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Windows.ApplicationModel.AppService;
using CouchGamingBarHelper.Core;
using CouchGamingBarHelper.Systems;
using CouchGamingBarHelper.Windows;

namespace CouchGamingBarHelper.Framepacer
{
    internal class FramepacerManager : Manager
    {
        private readonly FramepacerStatusProperty framepacerStatus;
        public FramepacerStatusProperty FramepacerStatus => framepacerStatus;

        private readonly StartFramepacerProperty startFramepacer;
        public StartFramepacerProperty StartFramepacer => startFramepacer;

        private readonly StopFramepacerProperty stopFramepacer;
        public StopFramepacerProperty StopFramepacer => stopFramepacer;

        private readonly BringFramepacerToFrontProperty bringFramepacerToFront;
        public BringFramepacerToFrontProperty BringFramepacerToFront => bringFramepacerToFront;

        public Func<bool> IsWidgetForeground { get; set; }

        private int _lastStatus;
        private DateTime _lastCheckTime = DateTime.MinValue;
        private int _bringToFrontInProgress;

        public FramepacerManager(AppServiceConnection connection) : base(connection)
        {
            _lastStatus = FramepacerHelper.GetStatus();
            framepacerStatus = new FramepacerStatusProperty(_lastStatus, this);
            startFramepacer = new StartFramepacerProperty(this);
            stopFramepacer = new StopFramepacerProperty(this);
            bringFramepacerToFront = new BringFramepacerToFrontProperty(this);
        }

        public void ExecuteStartFramepacer()
        {
            Logger.Info("FramepacerManager: User requested to start Framepacer.");
            FramepacerHelper.Start();
            UpdateStatus(true);
        }

        public void ExecuteStopFramepacer()
        {
            Logger.Info("FramepacerManager: User requested to stop Framepacer.");
            FramepacerHelper.Stop();
            UpdateStatus(true);
        }

        public void ExecuteBringFramepacerToFront()
        {
            Logger.Info("FramepacerManager: User requested to bring Framepacer to front.");

            if (Interlocked.CompareExchange(ref _bringToFrontInProgress, 1, 0) != 0)
            {
                Logger.Info("FramepacerManager: BringFramepacerToFront already in progress; ignoring duplicate request.");
                return;
            }

            Task.Run(async () =>
            {
                try
                {
                    await BringFramepacerToFrontAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "FramepacerManager: Unexpected error while bringing Framepacer to front.");
                }
                finally
                {
                    Interlocked.Exchange(ref _bringToFrontInProgress, 0);
                }
            });
        }

        private async Task BringFramepacerToFrontAsync()
        {
            // 1. Dismiss Xbox Game Bar first and wait for it to finish closing so it does not restore
            // focus to the previously active window on top of Framepacer.
            await InputSimulator.DismissGameBarAsync(IsWidgetForeground).ConfigureAwait(false);

            var candidatePids = new List<int>();
            IntPtr hWnd = FindFramepacerWindow(candidatePids, out int pid, out bool isVisible);

            // 2. If Framepacer is running but hidden/minimized to tray, ask its primary instance to restore its window.
            if (candidatePids.Count > 0 && (hWnd == IntPtr.Zero || !isVisible))
            {
                if (FramepacerHelper.TrySignalRestoreEvent())
                {
                    Logger.Info("Signaled Framepacer restore event to unhide window from tray.");
                    hWnd = await WaitForVisibleFramepacerWindowAsync(candidatePids, 300).ConfigureAwait(false);
                    if (hWnd != IntPtr.Zero)
                    {
                        pid = User32.GetWindowProcessId(hWnd);
                        isVisible = User32.IsWindowVisible(hWnd);
                    }
                }

                if (hWnd == IntPtr.Zero || !isVisible)
                {
                    Logger.Info("Re-activating running Framepacer instance to restore hidden window.");
                    FramepacerHelper.Start(allowReactivate: true);
                    hWnd = await WaitForVisibleFramepacerWindowAsync(candidatePids, 500).ConfigureAwait(false);
                    if (hWnd != IntPtr.Zero)
                    {
                        pid = User32.GetWindowProcessId(hWnd);
                        isVisible = User32.IsWindowVisible(hWnd);
                    }
                }
            }

            // 3. Bring the Framepacer window to foreground with short retries in case the prior app/game
            // reclaims focus while Game Bar finishes tearing down.
            if (hWnd != IntPtr.Zero && User32.IsWindow(hWnd))
            {
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    Logger.Info($"Bringing Framepacer window 0x{hWnd:X} (PID {pid}) to foreground (attempt {attempt}/3).");
                    bool focused = User32.ForceSetForegroundWindow(hWnd);
                    await Task.Delay(120).ConfigureAwait(false);

                    if (focused && User32.IsWindowForegroundForProcess(hWnd))
                    {
                        Logger.Info($"Framepacer window 0x{hWnd:X} (PID {pid}) is now in foreground.");
                        return;
                    }

                    // Re-check in case Framepacer replaced or showed a different top-level window
                    var refreshedHwnd = FindFramepacerWindow(null, out int refreshedPid, out _);
                    if (refreshedHwnd != IntPtr.Zero)
                    {
                        hWnd = refreshedHwnd;
                        pid = refreshedPid;
                    }
                }
            }

            // 4. Fallback: inspect system tray icons in case Framepacer is minimized to tray
            try
            {
                var trayItems = TrayInspectionManager.EnumerateTrayItems();
                var match = trayItems.FirstOrDefault(item =>
                    candidatePids.Contains(item.ProcessId) ||
                    (!string.IsNullOrEmpty(item.Name) && item.Name.IndexOf("framepacer", StringComparison.OrdinalIgnoreCase) >= 0));

                if (match != null)
                {
                    Logger.Info($"Activating Framepacer via tray item '{match.Name}' (PID {match.ProcessId}).");
                    TrayInspectionManager.ExecuteAction(new TrayActionRequest
                    {
                        ItemId = match.Id,
                        ProcessId = match.ProcessId,
                        Action = TrayAction.BringToFront,
                        X = match.X,
                        Y = match.Y
                    });

                    var restoredHwnd = await WaitForVisibleFramepacerWindowAsync(candidatePids, 400).ConfigureAwait(false);
                    if (restoredHwnd != IntPtr.Zero)
                    {
                        User32.ForceSetForegroundWindow(restoredHwnd);
                    }
                    return;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Tray fallback failed while bringing Framepacer to front.");
            }

            // 5. Final fallback: start/re-activate via executable or Steam URI
            FramepacerHelper.Start(allowReactivate: true);
            UpdateStatus(true);
        }

        private async Task<IntPtr> WaitForVisibleFramepacerWindowAsync(List<int> candidatePids, int timeoutMs)
        {
            int waited = 0;
            const int pollMs = 50;
            while (waited < timeoutMs)
            {
                var hWnd = FindFramepacerWindow(candidatePids, out _, out bool isVisible);
                if (hWnd != IntPtr.Zero && isVisible)
                {
                    return hWnd;
                }

                await Task.Delay(pollMs).ConfigureAwait(false);
                waited += pollMs;
            }

            return FindFramepacerWindow(candidatePids, out _, out _);
        }

        private IntPtr FindFramepacerWindow(List<int> candidatePids, out int matchedPid, out bool isVisible)
        {
            matchedPid = 0;
            isVisible = false;

            IntPtr hiddenFallback = IntPtr.Zero;
            int hiddenFallbackPid = 0;

            foreach (var procName in new[] { FramepacerHelper.FRAMEPACER_FILE_NAME, "framepacer32" })
            {
                try
                {
                    var procs = Process.GetProcessesByName(procName);
                    foreach (var p in procs)
                    {
                        try
                        {
                            if (!p.HasExited)
                            {
                                if (candidatePids != null && !candidatePids.Contains(p.Id))
                                {
                                    candidatePids.Add(p.Id);
                                }

                                p.Refresh();
                                IntPtr hWnd = p.MainWindowHandle;
                                if (hWnd == IntPtr.Zero || !User32.IsWindow(hWnd) || !User32.IsWindowVisible(hWnd))
                                {
                                    IntPtr enumerated = User32.FindTopLevelWindowForProcess(p.Id);
                                    if (enumerated != IntPtr.Zero)
                                    {
                                        hWnd = enumerated;
                                    }
                                }

                                if (hWnd != IntPtr.Zero && User32.IsWindow(hWnd))
                                {
                                    if (User32.IsWindowVisible(hWnd))
                                    {
                                        matchedPid = p.Id;
                                        isVisible = true;
                                        return hWnd;
                                    }

                                    if (hiddenFallback == IntPtr.Zero)
                                    {
                                        hiddenFallback = hWnd;
                                        hiddenFallbackPid = p.Id;
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Debug(ex, $"Inspecting Framepacer process window failed for PID {p.Id}.");
                        }
                        finally
                        {
                            try { p.Dispose(); } catch { }
                        }
                    }
                }
                catch { }
            }

            if (hiddenFallback != IntPtr.Zero)
            {
                matchedPid = hiddenFallbackPid;
                isVisible = false;
                return hiddenFallback;
            }

            return IntPtr.Zero;
        }

        private void UpdateStatus(bool force = false)
        {
            var now = DateTime.UtcNow;
            if (!force && (now - _lastCheckTime).TotalMilliseconds < 1500)
            {
                return;
            }
            _lastCheckTime = now;

            int currentStatus = FramepacerHelper.GetStatus();
            if (force || currentStatus != _lastStatus)
            {
                _lastStatus = currentStatus;
                Logger.Info($"Framepacer status changed to: {_lastStatus}");
                framepacerStatus.SetValue(_lastStatus, DateTime.UtcNow.Ticks);
            }
        }

        public override void Update()
        {
            base.Update();
            UpdateStatus(false);
        }
    }
}
