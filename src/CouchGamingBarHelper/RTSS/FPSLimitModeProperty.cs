using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.RTSS
{
    internal class FPSLimitModeProperty : HelperProperty<int, RTSSManager>
    {
        public FPSLimitModeProperty(RTSSManager inManager) : base(0, null, Function.FPSLimitMode, inManager)
        {
        }

        protected override void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);

            RTSSFPSLimiter.SetFPSLimitMode(Value);
        }
    }
}
