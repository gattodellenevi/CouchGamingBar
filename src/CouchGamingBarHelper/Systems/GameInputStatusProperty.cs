using Shared.Enums;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.Systems
{
    internal class GameInputStatusProperty : HelperProperty<int, SystemManager>
    {
        public GameInputStatusProperty(int inValue, SystemManager inManager) : base(inValue, null, Function.GameInputStatus, inManager)
        {
        }
    }
}
