using Shared.Data;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Windows.ApplicationModel.AppService;
using CouchGamingBarHelper.Core;
using CouchGamingBarHelper.Profile;
using CouchGamingBarHelper.Windows;

namespace CouchGamingBarHelper.Cursor
{
    internal class GamepadCursorManager : Manager, IDisposable
    {
        #region Native XInput & Multimedia Timer P/Invoke

        private const uint ERROR_SUCCESS = 0;

        private const ushort XINPUT_GAMEPAD_DPAD_UP = 0x0001;
        private const ushort XINPUT_GAMEPAD_DPAD_DOWN = 0x0002;
        private const ushort XINPUT_GAMEPAD_DPAD_LEFT = 0x0004;
        private const ushort XINPUT_GAMEPAD_DPAD_RIGHT = 0x0008;
        private const ushort XINPUT_GAMEPAD_START = 0x0010;
        private const ushort XINPUT_GAMEPAD_BACK = 0x0020;
        private const ushort XINPUT_GAMEPAD_LEFT_THUMB = 0x0040;
        private const ushort XINPUT_GAMEPAD_LEFT_SHOULDER = 0x0100;
        private const ushort XINPUT_GAMEPAD_RIGHT_SHOULDER = 0x0200;
        private const ushort XINPUT_GAMEPAD_A = 0x1000;
        private const ushort XINPUT_GAMEPAD_B = 0x2000;
        private const ushort XINPUT_GAMEPAD_X = 0x4000;
        private const ushort XINPUT_GAMEPAD_Y = 0x8000;

        private const ushort CHORD_MASK = XINPUT_GAMEPAD_BACK | XINPUT_GAMEPAD_START;

        private const ushort VK_ESCAPE = 0x1B;
        private const ushort VK_LEFT = 0x25;
        private const ushort VK_UP = 0x26;
        private const ushort VK_RIGHT = 0x27;
        private const ushort VK_DOWN = 0x28;

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_GAMEPAD
        {
            public ushort wButtons;
            public byte bLeftTrigger;
            public byte bRightTrigger;
            public short sThumbLX;
            public short sThumbLY;
            public short sThumbRX;
            public short sThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_STATE
        {
            public uint dwPacketNumber;
            public XINPUT_GAMEPAD Gamepad;
        }

        private static class NativeMethods
        {
            [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
            public static extern uint XInputGetState14(uint dwUserIndex, ref XINPUT_STATE pState);

            [DllImport("xinput1_3.dll", EntryPoint = "XInputGetState")]
            public static extern uint XInputGetState13(uint dwUserIndex, ref XINPUT_STATE pState);

            [DllImport("winmm.dll")]
            public static extern uint timeBeginPeriod(uint uMilliseconds);

            [DllImport("winmm.dll")]
            public static extern uint timeEndPeriod(uint uMilliseconds);
        }

        private static bool isXInput14Available = true;

        private static uint SafeXInputGetState(uint userIndex, ref XINPUT_STATE state)
        {
            if (isXInput14Available)
            {
                try
                {
                    return NativeMethods.XInputGetState14(userIndex, ref state);
                }
                catch (DllNotFoundException)
                {
                    isXInput14Available = false;
                }
                catch (EntryPointNotFoundException)
                {
                    isXInput14Available = false;
                }
            }

            try
            {
                return NativeMethods.XInputGetState13(userIndex, ref state);
            }
            catch
            {
                return 1167; // ERROR_DEVICE_NOT_CONNECTED
            }
        }

        #endregion

        private const int ACTIVE_TICK_MS = 4;            // ~250 Hz while Cursor Mode is active
        private const int PAUSED_TICK_MS = 50;           // ~20 Hz while paused (Game Bar foreground)
        private const int IDLE_CHORD_TICK_MS = 80;       // ~12.5 Hz only when opt-in idle chord is enabled
        private const double CHORD_HOLD_SECONDS = 0.40;  // 400ms View + Menu hold
        private const double RESUME_GRACE_SECONDS = 0.22;
        private const double DPAD_INITIAL_DELAY = 0.35;
        private const double DPAD_REPEAT_INTERVAL = 0.075;
        private const float RIGHT_STICK_DEADZONE = 0.22f;
        private const int SCROLL_EMIT_STEP = 30;         // Quarter-notch (120 / 4) for smooth scrolling

        private readonly ProfileStore store;
        private readonly object workerLock = new object();
        private Thread workerThread;
        private volatile bool stopRequested;
        private volatile bool isDisposed;
        private volatile bool resetInputGuardRequested;
        private volatile bool releaseButtonsRequested;

        private bool lastRunningGameValid;

        // Runtime hooks provided by Program.cs
        public Func<bool> IsWidgetForeground { get; set; }
        public Action OnRequestVirtualKeyboard { get; set; }
        public event Action<bool> EnabledStateChanged;

        // Properties
        public GamepadCursorEnabledProperty Enabled { get; }
        public GamepadCursorSpeedProperty Speed { get; }
        public GamepadCursorAccelerationProperty Acceleration { get; }
        public GamepadCursorDeadzoneProperty Deadzone { get; }
        public GamepadCursorAutoOffInGameProperty AutoOffInGame { get; }
        public GamepadCursorChordToggleProperty ChordToggle { get; }
        public GamepadCursorClickPresetProperty ClickPreset { get; }

        public GamepadCursorManager(AppServiceConnection connection, ProfileStore store) : base(connection)
        {
            this.store = store;

            int initialSpeed = store != null
                ? store.GetEffectiveValue(SettingsRegistry.GamepadCursorSpeed)
                : SettingsRegistry.GamepadCursorSpeed.DefaultValue;
            int initialAccel = store != null
                ? store.GetEffectiveValue(SettingsRegistry.GamepadCursorAcceleration)
                : SettingsRegistry.GamepadCursorAcceleration.DefaultValue;
            int initialDeadzone = store != null
                ? store.GetEffectiveValue(SettingsRegistry.GamepadCursorDeadzone)
                : SettingsRegistry.GamepadCursorDeadzone.DefaultValue;
            bool initialAutoOff = store != null
                ? store.GetEffectiveValue(SettingsRegistry.GamepadCursorAutoOffInGame)
                : SettingsRegistry.GamepadCursorAutoOffInGame.DefaultValue;
            bool initialChord = store != null
                ? store.GetEffectiveValue(SettingsRegistry.GamepadCursorChordToggle)
                : SettingsRegistry.GamepadCursorChordToggle.DefaultValue;
            int initialPreset = store != null
                ? store.GetEffectiveValue(SettingsRegistry.GamepadCursorClickPreset)
                : SettingsRegistry.GamepadCursorClickPreset.DefaultValue;

            // Always start disabled at helper boot so the user is never unexpectedly stuck in cursor mode
            Enabled = new GamepadCursorEnabledProperty(false, this);
            Speed = new GamepadCursorSpeedProperty(initialSpeed, this);
            Acceleration = new GamepadCursorAccelerationProperty(initialAccel, this);
            Deadzone = new GamepadCursorDeadzoneProperty(initialDeadzone, this);
            AutoOffInGame = new GamepadCursorAutoOffInGameProperty(initialAutoOff, this);
            ChordToggle = new GamepadCursorChordToggleProperty(initialChord, this);
            ClickPreset = new GamepadCursorClickPresetProperty(initialPreset, this);

            if (initialChord)
            {
                EnsureWorkerState();
            }

            Logger.Info($"GamepadCursorManager initialized: Speed={initialSpeed}, Accel={initialAccel}, Deadzone={initialDeadzone}%, AutoOffInGame={initialAutoOff}, ChordToggle={initialChord}, ClickPreset={initialPreset}");
        }

        public void ToggleEnabled()
        {
            bool next = !Enabled.Value;
            Logger.Info($"Toggling Gamepad Cursor Mode to {next}.");
            Enabled.SetValue(next);
        }

        public void OnRunningGameChanged(bool isGameRunning)
        {
            bool transitionedToGame = isGameRunning && !lastRunningGameValid;
            lastRunningGameValid = isGameRunning;

            if (transitionedToGame && AutoOffInGame.Value && Enabled.Value)
            {
                Logger.Info("Game became active and AutoOffInGame is enabled; disabling Gamepad Cursor Mode.");
                Enabled.SetValue(false);
            }
        }

        internal void OnEnabledPropertyChanged(bool isEnabled)
        {
            Logger.Info($"Gamepad Cursor Mode {(isEnabled ? "ENABLED" : "DISABLED")}.");
            if (isEnabled)
            {
                resetInputGuardRequested = true;
            }
            else
            {
                releaseButtonsRequested = true;
            }

            EnsureWorkerState();

            try
            {
                EnabledStateChanged?.Invoke(isEnabled);
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Error in EnabledStateChanged listener.");
            }
        }

        internal void OnChordTogglePropertyChanged(bool chordEnabled)
        {
            SaveSettings();
            EnsureWorkerState();
        }

        internal void OnClickPresetChanged()
        {
            releaseButtonsRequested = true;
            SaveSettings();
        }

        internal void OnSettingChanged()
        {
            SaveSettings();
        }

        private void SaveSettings()
        {
            if (store == null) return;

            try
            {
                store.SetEffectiveValue(SettingsRegistry.GamepadCursorSpeed, Speed.Value);
                store.SetEffectiveValue(SettingsRegistry.GamepadCursorAcceleration, Acceleration.Value);
                store.SetEffectiveValue(SettingsRegistry.GamepadCursorDeadzone, Deadzone.Value);
                store.SetEffectiveValue(SettingsRegistry.GamepadCursorAutoOffInGame, AutoOffInGame.Value);
                store.SetEffectiveValue(SettingsRegistry.GamepadCursorChordToggle, ChordToggle.Value);
                store.SetEffectiveValue(SettingsRegistry.GamepadCursorClickPreset, ClickPreset.Value);
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Failed to persist Gamepad Cursor settings.");
            }
        }

        private void EnsureWorkerState()
        {
            if (isDisposed) return;

            bool shouldRun = Enabled.Value || ChordToggle.Value;

            lock (workerLock)
            {
                if (shouldRun)
                {
                    if (workerThread == null || !workerThread.IsAlive)
                    {
                        stopRequested = false;
                        workerThread = new Thread(WorkerLoop)
                        {
                            Name = "GamepadCursorWorker",
                            IsBackground = true,
                            Priority = ThreadPriority.AboveNormal
                        };
                        workerThread.Start();
                        Logger.Info("Started GamepadCursorWorker thread.");
                    }
                }
                else
                {
                    if (workerThread != null && workerThread.IsAlive)
                    {
                        stopRequested = true;
                        Logger.Info("Stopping GamepadCursorWorker thread (idle 0% CPU mode).");
                    }
                }
            }
        }

        private void WorkerLoop()
        {
            bool highResTimerActive = false;
            bool leftDown = false;
            bool rightDown = false;
            bool middleDown = false;

            double remX = 0.0;
            double remY = 0.0;
            double remScrollY = 0.0;
            double remScrollX = 0.0;

            ushort prevButtons = 0;
            bool wasPaused = false;
            bool waitForButtonRelease = true;
            double resumeGraceRemaining = 0.0;

            double chordHeldSeconds = 0.0;
            bool chordLatched = false;

            ushort activeDpadButton = 0;
            double dpadRepeatTimer = 0.0;

            uint preferredSlot = 0;
            var stopwatch = Stopwatch.StartNew();
            double lastTickSec = stopwatch.Elapsed.TotalSeconds;

            void SetHighResTimer(bool enable)
            {
                if (enable == highResTimerActive) return;
                try
                {
                    if (enable)
                        NativeMethods.timeBeginPeriod(1);
                    else
                        NativeMethods.timeEndPeriod(1);
                    highResTimerActive = enable;
                }
                catch (Exception ex)
                {
                    Logger.Debug(ex, "Failed toggling multimedia timer period.");
                }
            }

            void ReleaseAllHeldButtons()
            {
                if (leftDown)
                {
                    InputSimulator.SendMouseButton(InputSimulator.MouseButton.Left, false);
                    leftDown = false;
                }
                if (rightDown)
                {
                    InputSimulator.SendMouseButton(InputSimulator.MouseButton.Right, false);
                    rightDown = false;
                }
                if (middleDown)
                {
                    InputSimulator.SendMouseButton(InputSimulator.MouseButton.Middle, false);
                    middleDown = false;
                }
            }

            try
            {
                while (!stopRequested && !isDisposed)
                {
                    bool isEnabled = Enabled.Value;
                    bool isChordEnabled = ChordToggle.Value;

                    if (!isEnabled && !isChordEnabled)
                    {
                        break;
                    }

                    double nowSec = stopwatch.Elapsed.TotalSeconds;
                    double dt = nowSec - lastTickSec;
                    lastTickSec = nowSec;
                    if (dt < 0.001) dt = 0.001;
                    if (dt > 0.05) dt = 0.05;

                    if (releaseButtonsRequested)
                    {
                        releaseButtonsRequested = false;
                        ReleaseAllHeldButtons();
                        remX = remY = remScrollX = remScrollY = 0.0;
                        activeDpadButton = 0;
                        dpadRepeatTimer = 0.0;
                    }

                    if (resetInputGuardRequested)
                    {
                        resetInputGuardRequested = false;
                        waitForButtonRelease = true;
                        resumeGraceRemaining = RESUME_GRACE_SECONDS;
                        remX = remY = remScrollX = remScrollY = 0.0;
                    }

                    bool widgetForeground = false;
                    try
                    {
                        widgetForeground = IsWidgetForeground != null && IsWidgetForeground();
                    }
                    catch { }

                    // Read first connected controller (preferring the last active slot)
                    XINPUT_STATE state = default;
                    bool hasController = TryReadActiveController(ref preferredSlot, out state);

                    // 1. Idle chord-watch mode (Cursor Mode is OFF, opt-in chord toggle is ON)
                    if (!isEnabled)
                    {
                        ReleaseAllHeldButtons();
                        SetHighResTimer(false);
                        prevButtons = hasController ? state.Gamepad.wButtons : (ushort)0;
                        wasPaused = false;

                        if (hasController && !widgetForeground && (state.Gamepad.wButtons & CHORD_MASK) == CHORD_MASK)
                        {
                            if (!chordLatched)
                            {
                                chordHeldSeconds += dt;
                                if (chordHeldSeconds >= CHORD_HOLD_SECONDS)
                                {
                                    chordLatched = true;
                                    chordHeldSeconds = 0.0;
                                    Logger.Info("View + Menu chord detected: enabling Gamepad Cursor Mode.");
                                    Enabled.SetValue(true);
                                }
                            }
                        }
                        else
                        {
                            chordHeldSeconds = 0.0;
                            chordLatched = false;
                        }

                        Thread.Sleep(IDLE_CHORD_TICK_MS);
                        continue;
                    }

                    // 2. Active Cursor Mode, but paused while Game Bar / Widget is foreground
                    if (widgetForeground || !hasController)
                    {
                        if (!wasPaused)
                        {
                            ReleaseAllHeldButtons();
                            remX = remY = remScrollX = remScrollY = 0.0;
                            activeDpadButton = 0;
                            dpadRepeatTimer = 0.0;
                            wasPaused = true;
                        }
                        SetHighResTimer(false);
                        prevButtons = hasController ? state.Gamepad.wButtons : (ushort)0;
                        chordHeldSeconds = 0.0;
                        if (!hasController || (state.Gamepad.wButtons & CHORD_MASK) != CHORD_MASK)
                        {
                            chordLatched = false;
                        }
                        Thread.Sleep(PAUSED_TICK_MS);
                        continue;
                    }

                    // Resuming from widget foreground or freshly enabled
                    if (wasPaused)
                    {
                        wasPaused = false;
                        waitForButtonRelease = true;
                        resumeGraceRemaining = RESUME_GRACE_SECONDS;
                        prevButtons = state.Gamepad.wButtons;
                    }

                    SetHighResTimer(true);

                    var gp = state.Gamepad;
                    ushort buttons = gp.wButtons;

                    // Active-mode quick-exit chord (always available while active: hold View + Menu 400ms)
                    if ((buttons & CHORD_MASK) == CHORD_MASK)
                    {
                        if (!chordLatched)
                        {
                            chordHeldSeconds += dt;
                            if (chordHeldSeconds >= CHORD_HOLD_SECONDS)
                            {
                                chordLatched = true;
                                chordHeldSeconds = 0.0;
                                ReleaseAllHeldButtons();
                                Logger.Info("View + Menu chord detected: disabling Gamepad Cursor Mode.");
                                Enabled.SetValue(false);
                                prevButtons = buttons;
                                Thread.Sleep(PAUSED_TICK_MS);
                                continue;
                            }
                        }
                    }
                    else
                    {
                        chordHeldSeconds = 0.0;
                        chordLatched = false;
                    }

                    // Grace period & release-guard after toggling ON or closing Game Bar
                    if (resumeGraceRemaining > 0.0)
                    {
                        resumeGraceRemaining -= dt;
                    }
                    if (waitForButtonRelease)
                    {
                        ushort clickMask = ClickPreset.Value == 1
                            ? (ushort)(XINPUT_GAMEPAD_RIGHT_SHOULDER | XINPUT_GAMEPAD_LEFT_SHOULDER | XINPUT_GAMEPAD_LEFT_THUMB)
                            : (ushort)(XINPUT_GAMEPAD_A | XINPUT_GAMEPAD_X | XINPUT_GAMEPAD_B | XINPUT_GAMEPAD_Y | XINPUT_GAMEPAD_LEFT_THUMB);
                        if ((buttons & clickMask) == 0 && resumeGraceRemaining <= 0.0)
                        {
                            waitForButtonRelease = false;
                            prevButtons = buttons;
                        }
                    }

                    // --- Left Stick: Cursor Movement ---
                    float lx = Math.Max(-1.0f, Math.Min(1.0f, gp.sThumbLX / 32767.0f));
                    float ly = Math.Max(-1.0f, Math.Min(1.0f, -gp.sThumbLY / 32767.0f)); // Invert Y for screen coords
                    float deadzone = Math.Max(0.05f, Math.Min(0.35f, Deadzone.Value / 100.0f));
                    float mag = (float)Math.Sqrt(lx * lx + ly * ly);

                    if (mag > deadzone)
                    {
                        float norm = Math.Min(1.0f, (mag - deadzone) / (1.0f - deadzone));
                        double exponent = Math.Max(1.0, Math.Min(3.0, Acceleration.Value / 10.0));
                        double curved = 0.12 * norm + 0.88 * Math.Pow(norm, exponent);

                        double basePxPerSec = 260.0 + Speed.Value * 150.0;

                        // Analog trigger modifiers: LT slows down for precision, RT speeds up
                        double speedMult = 1.0;
                        if (gp.bLeftTrigger > 25)
                        {
                            double lt = (gp.bLeftTrigger - 25.0) / 230.0;
                            speedMult *= (1.0 - 0.72 * lt); // Down to 0.28x precision
                        }
                        if (gp.bRightTrigger > 25)
                        {
                            double rt = (gp.bRightTrigger - 25.0) / 230.0;
                            speedMult *= (1.0 + 1.0 * rt);  // Up to 2.0x turbo
                        }

                        double ux = lx / mag;
                        double uy = ly / mag;
                        double step = curved * basePxPerSec * speedMult * dt;

                        remX += ux * step;
                        remY += uy * step;

                        int moveX = (int)Math.Truncate(remX);
                        int moveY = (int)Math.Truncate(remY);
                        if (moveX != 0 || moveY != 0)
                        {
                            remX -= moveX;
                            remY -= moveY;
                            InputSimulator.SendMouseMove(moveX, moveY);
                        }
                    }
                    else
                    {
                        remX = 0.0;
                        remY = 0.0;
                    }

                    // --- Right Stick: Smooth Vertical & Horizontal Scrolling ---
                    float rx = Math.Max(-1.0f, Math.Min(1.0f, gp.sThumbRX / 32767.0f));
                    float ry = Math.Max(-1.0f, Math.Min(1.0f, gp.sThumbRY / 32767.0f));
                    float rMag = (float)Math.Sqrt(rx * rx + ry * ry);

                    if (rMag > RIGHT_STICK_DEADZONE)
                    {
                        float rNorm = Math.Min(1.0f, (rMag - RIGHT_STICK_DEADZONE) / (1.0f - RIGHT_STICK_DEADZONE));
                        double rCurved = rNorm * rNorm;
                        double scrollUnitsPerSec = 900.0 + Speed.Value * 85.0;

                        remScrollY += (ry / rMag) * rCurved * scrollUnitsPerSec * dt;
                        remScrollX += (rx / rMag) * rCurved * scrollUnitsPerSec * dt;

                        if (Math.Abs(remScrollY) >= SCROLL_EMIT_STEP)
                        {
                            int steps = (int)(remScrollY / SCROLL_EMIT_STEP);
                            int wheelDelta = steps * SCROLL_EMIT_STEP;
                            remScrollY -= wheelDelta;
                            InputSimulator.SendMouseWheel(wheelDelta, horizontal: false);
                        }

                        if (Math.Abs(remScrollX) >= SCROLL_EMIT_STEP)
                        {
                            int steps = (int)(remScrollX / SCROLL_EMIT_STEP);
                            int hWheelDelta = steps * SCROLL_EMIT_STEP;
                            remScrollX -= hWheelDelta;
                            InputSimulator.SendMouseWheel(hWheelDelta, horizontal: true);
                        }
                    }
                    else
                    {
                        remScrollY = 0.0;
                        remScrollX = 0.0;
                    }

                    // --- Buttons & Actions ---
                    if (!waitForButtonRelease && (buttons & CHORD_MASK) != CHORD_MASK)
                    {
                        bool useBumperPreset = ClickPreset.Value == 1;
                        ushort leftClickMask = useBumperPreset ? XINPUT_GAMEPAD_RIGHT_SHOULDER : XINPUT_GAMEPAD_A;
                        ushort rightClickMask = useBumperPreset ? XINPUT_GAMEPAD_LEFT_SHOULDER : XINPUT_GAMEPAD_X;

                        // Left mouse button (press & hold for drag)
                        bool wantLeft = (buttons & leftClickMask) != 0;
                        if (wantLeft != leftDown)
                        {
                            InputSimulator.SendMouseButton(InputSimulator.MouseButton.Left, wantLeft);
                            leftDown = wantLeft;
                        }

                        // Right mouse button
                        bool wantRight = (buttons & rightClickMask) != 0;
                        if (wantRight != rightDown)
                        {
                            InputSimulator.SendMouseButton(InputSimulator.MouseButton.Right, wantRight);
                            rightDown = wantRight;
                        }

                        // Middle mouse button (Left stick click / L3)
                        bool wantMiddle = (buttons & XINPUT_GAMEPAD_LEFT_THUMB) != 0;
                        if (wantMiddle != middleDown)
                        {
                            InputSimulator.SendMouseButton(InputSimulator.MouseButton.Middle, wantMiddle);
                            middleDown = wantMiddle;
                        }

                        ushort newlyPressed = (ushort)(buttons & ~prevButtons);

                        // Y: Open Virtual Keyboard
                        if ((newlyPressed & XINPUT_GAMEPAD_Y) != 0)
                        {
                            try
                            {
                                OnRequestVirtualKeyboard?.Invoke();
                            }
                            catch (Exception ex)
                            {
                                Logger.Warn(ex, "Failed to invoke virtual keyboard from Gamepad Cursor Mode.");
                            }
                        }

                        if (!useBumperPreset)
                        {
                            // Standard preset extras: B = Escape, LB = Back (Alt+Left), RB = Forward (Alt+Right)
                            if ((newlyPressed & XINPUT_GAMEPAD_B) != 0)
                            {
                                InputSimulator.SendKeyTap(VK_ESCAPE);
                            }
                            if ((newlyPressed & XINPUT_GAMEPAD_LEFT_SHOULDER) != 0)
                            {
                                InputSimulator.SendKeyCombo(false, true, false, false, VK_LEFT);
                            }
                            if ((newlyPressed & XINPUT_GAMEPAD_RIGHT_SHOULDER) != 0)
                            {
                                InputSimulator.SendKeyCombo(false, true, false, false, VK_RIGHT);
                            }
                        }

                        // D-Pad -> Arrow keys with repeat
                        ushort currentDpad = (ushort)(buttons & (XINPUT_GAMEPAD_DPAD_UP | XINPUT_GAMEPAD_DPAD_DOWN | XINPUT_GAMEPAD_DPAD_LEFT | XINPUT_GAMEPAD_DPAD_RIGHT));
                        if (currentDpad != 0)
                        {
                            if (currentDpad != activeDpadButton)
                            {
                                activeDpadButton = currentDpad;
                                dpadRepeatTimer = DPAD_INITIAL_DELAY;
                                SendDpadArrow(currentDpad);
                            }
                            else
                            {
                                dpadRepeatTimer -= dt;
                                if (dpadRepeatTimer <= 0.0)
                                {
                                    dpadRepeatTimer = DPAD_REPEAT_INTERVAL;
                                    SendDpadArrow(currentDpad);
                                }
                            }
                        }
                        else
                        {
                            activeDpadButton = 0;
                            dpadRepeatTimer = 0.0;
                        }
                    }

                    prevButtons = buttons;
                    Thread.Sleep(ACTIVE_TICK_MS);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Unhandled exception in GamepadCursorWorker loop.");
            }
            finally
            {
                ReleaseAllHeldButtons();
                SetHighResTimer(false);
                Logger.Info("GamepadCursorWorker thread exited cleanly.");
            }
        }

        private static void SendDpadArrow(ushort dpadMask)
        {
            if ((dpadMask & XINPUT_GAMEPAD_DPAD_UP) != 0) InputSimulator.SendKeyTap(VK_UP);
            else if ((dpadMask & XINPUT_GAMEPAD_DPAD_DOWN) != 0) InputSimulator.SendKeyTap(VK_DOWN);
            else if ((dpadMask & XINPUT_GAMEPAD_DPAD_LEFT) != 0) InputSimulator.SendKeyTap(VK_LEFT);
            else if ((dpadMask & XINPUT_GAMEPAD_DPAD_RIGHT) != 0) InputSimulator.SendKeyTap(VK_RIGHT);
        }

        private static bool TryReadActiveController(ref uint preferredSlot, out XINPUT_STATE activeState)
        {
            activeState = default;

            // Fast path: check preferred slot first
            XINPUT_STATE prefState = default;
            bool prefConnected = SafeXInputGetState(preferredSlot, ref prefState) == ERROR_SUCCESS;
            if (prefConnected && HasMeaningfulInput(ref prefState.Gamepad))
            {
                activeState = prefState;
                return true;
            }

            // Check other slots in case the user is using controller #2/#3/#4
            for (uint slot = 0; slot < 4; slot++)
            {
                if (slot == preferredSlot) continue;

                XINPUT_STATE candidate = default;
                if (SafeXInputGetState(slot, ref candidate) == ERROR_SUCCESS)
                {
                    if (HasMeaningfulInput(ref candidate.Gamepad) || !prefConnected)
                    {
                        preferredSlot = slot;
                        activeState = candidate;
                        return true;
                    }
                }
            }

            if (prefConnected)
            {
                activeState = prefState;
                return true;
            }

            return false;
        }

        private static bool HasMeaningfulInput(ref XINPUT_GAMEPAD gp)
        {
            return gp.wButtons != 0 ||
                   gp.bLeftTrigger > 25 ||
                   gp.bRightTrigger > 25 ||
                   Math.Abs((int)gp.sThumbLX) > 4000 ||
                   Math.Abs((int)gp.sThumbLY) > 4000 ||
                   Math.Abs((int)gp.sThumbRX) > 4000 ||
                   Math.Abs((int)gp.sThumbRY) > 4000;
        }

        public void Dispose()
        {
            isDisposed = true;
            stopRequested = true;
            try
            {
                if (workerThread != null && workerThread.IsAlive)
                {
                    workerThread.Join(500);
                }
            }
            catch { }
        }
    }
}
