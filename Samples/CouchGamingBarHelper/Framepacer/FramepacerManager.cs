using Shared.Data;
using Shared.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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

        private int _lastStatus;
        private DateTime _lastCheckTime = DateTime.MinValue;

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

            var candidatePids = new List<int>();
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
                                candidatePids.Add(p.Id);
                                p.Refresh();
                                IntPtr hWnd = p.MainWindowHandle;
                                if (hWnd == IntPtr.Zero)
                                {
                                    hWnd = User32.FindTopLevelWindowForProcess(p.Id);
                                }

                                if (hWnd != IntPtr.Zero && User32.IsWindow(hWnd))
                                {
                                    Logger.Info($"Bringing Framepacer window 0x{hWnd:X} (PID {p.Id}) to foreground.");
                                    if (User32.ForceSetForegroundWindow(hWnd))
                                    {
                                        return;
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

            // Fallback: inspect system tray icons in case Framepacer is minimized to tray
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
                    return;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Tray fallback failed while bringing Framepacer to front.");
            }

            // Final fallback: start/re-activate via executable or Steam URI
            FramepacerHelper.Start();
            UpdateStatus(true);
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
