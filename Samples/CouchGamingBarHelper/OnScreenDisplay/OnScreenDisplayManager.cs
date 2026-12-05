using Shared.Enums;
using Windows.ApplicationModel.AppService;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.OnScreenDisplay
{
    internal abstract class OnScreenDisplayManager : Manager, IOnScreenDisplayProvider
    {
        protected int onScreenDisplayLevel;
        protected ApplicationState applicationState;

        protected OnScreenDisplayManager(AppServiceConnection connection) : base(connection)
        {
            onScreenDisplayLevel = 0;
            applicationState = ApplicationState.Unknown;
        }

        public virtual bool IsInUsed { get ; set ; }

        public virtual bool IsInstalled => false;

        public virtual void SetLevel(int level)
        {
            onScreenDisplayLevel = level;
        }
    }
}
