using Shared.Enums;

namespace XboxGamingBar.Data
{
    internal class FramepacerStatusProperty : WidgetProperty<int>
    {
        public FramepacerStatusProperty() : base(-1, null, Function.FramepacerStatus)
        {
        }

        protected override bool ShouldSendNotifyMessage() => false;
    }
}
