using Shared.Data;
using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Profile
{
    internal class PerGameProfileProperty : HelperProperty<bool, ProfileManager>
    {
        public PerGameProfileProperty(IProperty inParentProperty, ProfileManager inManager) : base(false, inParentProperty, Function.PerGameProfile, inManager)
        {
        }

        protected override void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);

            //Logger.Info($"Use {(Value ? "per-game" : "global")} profile.");
        }
    }
}
