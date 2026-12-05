using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.AMD
{
    internal class FocusingOnOSDSliderProperty : HelperProperty<bool, AMDManager>
    {
        public FocusingOnOSDSliderProperty(AMDManager inManager) : base(false, null, Function.FocusingOnOSDSlider, inManager)
        {
        }
    }
}
