using Shared.Enums;
using XboxGamingBarHelper.Core;

namespace XboxGamingBarHelper.Framepacer
{
    internal class FramepacerStatusProperty : HelperProperty<int, FramepacerManager>
    {
        public FramepacerStatusProperty(int inValue, FramepacerManager inManager) : base(inValue, null, Function.FramepacerStatus, inManager)
        {
        }
    }
}
