using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.AMD
{
    internal class AMDSettingsSupportedProperty : HelperProperty<bool, AMDManager>
    {
        public AMDSettingsSupportedProperty(bool inValue, AMDManager inManager) : base(inValue, null, Function.Support_AMDSettings, inManager)
        {
        }
    }
}
