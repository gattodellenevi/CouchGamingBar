using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Systems
{
    internal class HDRSupportedProperty : HelperProperty<bool, SystemManager>
    {
        public HDRSupportedProperty(bool inValue, SystemManager inManager) : base(inValue, null, Function.HDRSupported, inManager)
        {
        }
    }
}
