using Windows.ApplicationModel.AppService;

namespace CouchGamingBarHelper.Core
{
    internal interface IManager
    {
        AppServiceConnection Connection { get; set; }

        void Update();
    }
}
