using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Nvidia
{
    internal class NvidiaVSyncSupportedProperty : HelperProperty<bool, NvidiaManager>
    {
        public NvidiaVSyncSupportedProperty(bool inValue, NvidiaManager inManager)
            : base(inValue, null, Function.NvidiaVSyncSupported, inManager)
        {
        }
    }
}
