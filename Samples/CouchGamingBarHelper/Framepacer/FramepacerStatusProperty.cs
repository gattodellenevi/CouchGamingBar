using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Framepacer
{
    internal class FramepacerStatusProperty : HelperProperty<int, FramepacerManager>
    {
        public FramepacerStatusProperty(int inValue, FramepacerManager inManager) : base(inValue, null, Function.FramepacerStatus, inManager)
        {
        }
    }
}
