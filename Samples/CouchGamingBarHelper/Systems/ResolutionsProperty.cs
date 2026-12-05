using Shared.Data;
using Shared.Enums;
using CouchGamingBarHelper.Core;
using CouchGamingBarHelper.Windows;

namespace CouchGamingBarHelper.Systems
{
    internal class ResolutionsProperty : HelperProperty<Resolutions, SystemManager>
    {
        public ResolutionsProperty(Resolutions inValue, SystemManager inManager) : base(inValue, null, Function.Resolutions, inManager)
        {
        }
    }
}
