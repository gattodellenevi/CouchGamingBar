using Shared.Enums;
using Windows.UI.Xaml.Controls;

namespace CouchGamingBar.Data
{
    internal class GamepadCursorEnabledProperty : WidgetToggleProperty
    {
        public GamepadCursorEnabledProperty(ToggleSwitch inUI, Page inOwner)
            : base(false, Function.GamepadCursorEnabled, inUI, inOwner)
        {
        }
    }

    internal class GamepadCursorSpeedProperty : WidgetSliderProperty
    {
        public GamepadCursorSpeedProperty(int inValue, Slider inControl, Page inOwner)
            : base(inValue, Function.GamepadCursorSpeed, inControl, inOwner)
        {
        }
    }

    internal class GamepadCursorAccelerationProperty : WidgetSliderProperty
    {
        public GamepadCursorAccelerationProperty(int inValue, Slider inControl, Page inOwner)
            : base(inValue, Function.GamepadCursorAcceleration, inControl, inOwner)
        {
        }
    }

    internal class GamepadCursorDeadzoneProperty : WidgetSliderProperty
    {
        public GamepadCursorDeadzoneProperty(int inValue, Slider inControl, Page inOwner)
            : base(inValue, Function.GamepadCursorDeadzone, inControl, inOwner)
        {
        }
    }

    internal class GamepadCursorAutoOffInGameProperty : WidgetToggleProperty
    {
        public GamepadCursorAutoOffInGameProperty(ToggleSwitch inUI, Page inOwner)
            : base(true, Function.GamepadCursorAutoOffInGame, inUI, inOwner)
        {
        }
    }

    internal class GamepadCursorChordToggleProperty : WidgetToggleProperty
    {
        public GamepadCursorChordToggleProperty(ToggleSwitch inUI, Page inOwner)
            : base(false, Function.GamepadCursorChordToggle, inUI, inOwner)
        {
        }
    }

    internal class GamepadCursorClickPresetProperty : WidgetProperty<int>
    {
        public GamepadCursorClickPresetProperty(int inValue = 0)
            : base(inValue, null, Function.GamepadCursorClickPreset)
        {
        }
    }
}
