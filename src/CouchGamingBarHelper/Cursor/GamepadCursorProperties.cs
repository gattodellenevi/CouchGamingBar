using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Cursor
{
    internal class GamepadCursorEnabledProperty : HelperProperty<bool, GamepadCursorManager>
    {
        public GamepadCursorEnabledProperty(bool inValue, GamepadCursorManager inManager)
            : base(inValue, null, Function.GamepadCursorEnabled, inManager)
        {
        }

        protected override void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);
            Manager?.OnEnabledPropertyChanged(Value);
        }
    }

    internal class GamepadCursorSpeedProperty : HelperProperty<int, GamepadCursorManager>
    {
        public GamepadCursorSpeedProperty(int inValue, GamepadCursorManager inManager)
            : base(inValue, null, Function.GamepadCursorSpeed, inManager)
        {
        }

        protected override void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);
            Manager?.OnSettingChanged();
        }
    }

    internal class GamepadCursorAccelerationProperty : HelperProperty<int, GamepadCursorManager>
    {
        public GamepadCursorAccelerationProperty(int inValue, GamepadCursorManager inManager)
            : base(inValue, null, Function.GamepadCursorAcceleration, inManager)
        {
        }

        protected override void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);
            Manager?.OnSettingChanged();
        }
    }

    internal class GamepadCursorDeadzoneProperty : HelperProperty<int, GamepadCursorManager>
    {
        public GamepadCursorDeadzoneProperty(int inValue, GamepadCursorManager inManager)
            : base(inValue, null, Function.GamepadCursorDeadzone, inManager)
        {
        }

        protected override void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);
            Manager?.OnSettingChanged();
        }
    }

    internal class GamepadCursorAutoOffInGameProperty : HelperProperty<bool, GamepadCursorManager>
    {
        public GamepadCursorAutoOffInGameProperty(bool inValue, GamepadCursorManager inManager)
            : base(inValue, null, Function.GamepadCursorAutoOffInGame, inManager)
        {
        }

        protected override void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);
            Manager?.OnSettingChanged();
        }
    }

    internal class GamepadCursorChordToggleProperty : HelperProperty<bool, GamepadCursorManager>
    {
        public GamepadCursorChordToggleProperty(bool inValue, GamepadCursorManager inManager)
            : base(inValue, null, Function.GamepadCursorChordToggle, inManager)
        {
        }

        protected override void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);
            Manager?.OnChordTogglePropertyChanged(Value);
        }
    }

    internal class GamepadCursorClickPresetProperty : HelperProperty<int, GamepadCursorManager>
    {
        public GamepadCursorClickPresetProperty(int inValue, GamepadCursorManager inManager)
            : base(inValue, null, Function.GamepadCursorClickPreset, inManager)
        {
        }

        protected override void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);
            Manager?.OnClickPresetChanged();
        }
    }
}
