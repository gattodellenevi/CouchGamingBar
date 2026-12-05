using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Settings
{
    internal class IsForegroundProperty : HelperProperty<bool, SettingsManager>
    {
        public IsForegroundProperty(SettingsManager inManager) : base(true, null, Function.Foreground, inManager)
        {
        }

        protected override bool ShouldSendNotifyMessage()
        {
            //return base.ShouldSendNotifyMessage();
            return false;
        }
    }
}
