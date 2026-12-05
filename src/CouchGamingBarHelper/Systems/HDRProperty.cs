using Shared.Enums;
using CouchGamingBarHelper.Core;
using CouchGamingBarHelper.Windows;

namespace CouchGamingBarHelper.Systems
{
    internal class HDRProperty : HelperProperty<bool, SystemManager>
    {
        public HDRProperty(bool inValue, SystemManager inManager) : base(inValue, null, Function.HDR, inManager)
        {
        }

        protected override void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);

            var (supported, enabled) = User32.GetHDRStatus();
            if (supported && enabled != Value)
            {
                User32.SetHDR(Value);
            }
        }
    }
}
