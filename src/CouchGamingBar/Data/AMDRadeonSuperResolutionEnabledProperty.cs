using Shared.Enums;
using Windows.UI.Xaml.Controls;

namespace CouchGamingBar.Data
{
    internal class AMDRadeonSuperResolutionEnabledProperty : WidgetToggleProperty
    {
        public AMDRadeonSuperResolutionEnabledProperty(ToggleSwitch inUI, Page inOwner) : base(false, Function.AMDRadeonSuperResolutionEnabled, inUI, inOwner)
        {
        }
    }
}
