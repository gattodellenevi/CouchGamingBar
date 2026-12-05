using System;
using System.Threading.Tasks;
using Windows.Gaming.Input;
using Windows.Storage;
using Windows.UI.Xaml;

namespace CouchGamingBar.Utilities
{
    public static class HapticsManager
    {
        private const string SETTING_HAPTICS_ENABLED = "ControllerHapticsEnabled";
        private const string SETTING_AUDIO_ENABLED = "ConsoleAudioEnabled";

        private static bool _isHapticsEnabled = true;
        private static bool _isAudioEnabled = true;
        private static long _lastTickTimestamp = 0;

        public static bool IsHapticsEnabled
        {
            get => _isHapticsEnabled;
            set
            {
                _isHapticsEnabled = value;
                try
                {
                    ApplicationData.Current.LocalSettings.Values[SETTING_HAPTICS_ENABLED] = value;
                }
                catch { }
            }
        }

        public static bool IsAudioEnabled
        {
            get => _isAudioEnabled;
            set
            {
                _isAudioEnabled = value;
                try
                {
                    ApplicationData.Current.LocalSettings.Values[SETTING_AUDIO_ENABLED] = value;
                    ApplyAudioState(value);
                }
                catch { }
            }
        }

        public static void Initialize()
        {
            try
            {
                var settings = ApplicationData.Current.LocalSettings.Values;
                if (settings.TryGetValue(SETTING_HAPTICS_ENABLED, out var hVal) && hVal is bool bH)
                {
                    _isHapticsEnabled = bH;
                }
                if (settings.TryGetValue(SETTING_AUDIO_ENABLED, out var aVal) && aVal is bool bA)
                {
                    _isAudioEnabled = bA;
                }
                ApplyAudioState(_isAudioEnabled);
            }
            catch { }
        }

        public static void ApplyAudioState(bool enabled)
        {
            try
            {
                ElementSoundPlayer.State = enabled
                    ? ElementSoundPlayerState.On
                    : ElementSoundPlayerState.Off;
                ElementSoundPlayer.SpatialAudioMode = ElementSpatialAudioMode.Off;
            }
            catch { }
        }

        /// <summary>
        /// Subtle high-frequency vibration tick for slider adjustments (Brightness, Volume, FPS limits)
        /// Throttled to avoid saturating motor commands during fast thumbstick scrubbing.
        /// </summary>
        public static void VibrateTick()
        {
            if (!_isHapticsEnabled) return;
            long now = DateTime.UtcNow.Ticks;
            if (now - _lastTickTimestamp < TimeSpan.FromMilliseconds(45).Ticks) return;
            _lastTickTimestamp = now;

            PlayVibration(0.02, 0.04, 0.0, 0.0, 20);
        }

        /// <summary>
        /// Crisp click vibration for toggle switches and button activations
        /// </summary>
        public static void VibrateClick()
        {
            if (!_isHapticsEnabled) return;
            PlayVibration(0.06, 0.06, 0.0, 0.0, 32);
        }

        /// <summary>
        /// Subtle impulse trigger pulse on LT/RT trigger switch, with light motor rumble
        /// </summary>
        public static void VibrateTabSwitch(bool isLeft)
        {
            if (!_isHapticsEnabled) return;
            double leftTrigger = isLeft ? 0.14 : 0.0;
            double rightTrigger = isLeft ? 0.0 : 0.14;
            PlayVibration(0.03, 0.03, leftTrigger, rightTrigger, 28);
        }

        private static void PlayVibration(double leftMotor, double rightMotor, double leftTrigger, double rightTrigger, int durationMs)
        {
            try
            {
                var gamepads = Gamepad.Gamepads;
                if (gamepads == null || gamepads.Count == 0) return;

                var vibration = new GamepadVibration
                {
                    LeftMotor = leftMotor,
                    RightMotor = rightMotor,
                    LeftTrigger = leftTrigger,
                    RightTrigger = rightTrigger
                };

                foreach (var gamepad in gamepads)
                {
                    try { gamepad.Vibration = vibration; } catch { }
                }

                Task.Delay(durationMs).ContinueWith(_ =>
                {
                    var stop = new GamepadVibration
                    {
                        LeftMotor = 0.0,
                        RightMotor = 0.0,
                        LeftTrigger = 0.0,
                        RightTrigger = 0.0
                    };
                    try
                    {
                        foreach (var gamepad in Gamepad.Gamepads)
                        {
                            try { gamepad.Vibration = stop; } catch { }
                        }
                    }
                    catch { }
                });
            }
            catch { }
        }
    }
}
