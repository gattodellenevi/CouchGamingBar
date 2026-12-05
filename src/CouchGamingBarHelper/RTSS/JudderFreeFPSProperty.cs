using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.RTSS
{
    internal class JudderFreeFPSProperty : HelperProperty<bool, RTSSManager>
    {
        public JudderFreeFPSProperty(RTSSManager inManager) : base(true, null, Function.JudderFreeFPS, inManager)
        {
        }
    }
}
