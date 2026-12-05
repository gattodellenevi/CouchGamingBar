using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Settings
{
    internal class OnScreenDisplayProviderInstalledProperty : HelperProperty<bool, SettingsManager>
    {
        public OnScreenDisplayProviderInstalledProperty(SettingsManager inManager) : base(false, null, Function.Settings_OnScreenDisplayProviderInstalled, inManager)
        {

        }
    }
}
