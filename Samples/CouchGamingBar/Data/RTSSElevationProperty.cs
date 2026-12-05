using Shared.Enums;
using System;
using System.Threading.Tasks;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace CouchGamingBar.Data
{
    internal class RTSSElevationProperty : WidgetPropertyWithAdditionalUI<int, Border, TextBlock>
    {
        private readonly TextBlock subtitleText;
        private static readonly Color ElevatedColor = Color.FromArgb(255, 16, 124, 65);         // Xbox Green #107C41
        private static readonly Color ElevatedBorderColor = Color.FromArgb(255, 22, 152, 80);   // Emerald Border #169850
        private static readonly Color StandardColor = Color.FromArgb(255, 202, 138, 4);          // Amber #CA8A04
        private static readonly Color OfflineColor = Color.FromArgb(255, 58, 58, 64);          // Neutral Slate #3A3A40
        private static readonly Color OfflineBorderColor = Color.FromArgb(255, 82, 82, 91);    // Neutral Border #52525B
        private static readonly Color OfflineTextColor = Color.FromArgb(255, 208, 208, 216);   // Muted Light Text #D0D0D8
        private static readonly Color WhiteColor = Colors.White;

        public RTSSElevationProperty(Border inBadgeBorder, TextBlock inBadgeText, TextBlock inSubtitleText, Page inOwner)
            : base(0, Function.RTSSElevation, inBadgeBorder, inBadgeText, inOwner)
        {
            subtitleText = inSubtitleText;
        }

        public override bool SetValue(object newValue, long updatedTime = 0)
        {
            var result = base.SetValue(newValue, updatedTime);

            int status = Value;
            if (newValue is int i)
            {
                status = i;
            }
            else if (newValue is string s && int.TryParse(s, out var parsed))
            {
                status = parsed;
            }

            if (UI != null && AdditionalUI != null && Owner != null)
            {
                var _ = Owner.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    UpdateUI(status, true);
                });
            }

            return result;
        }

        public override async Task Sync()
        {
            await base.Sync();

            if (UI != null && AdditionalUI != null && Owner != null)
            {
                bool isConnected = App.Connection != null;
                await Owner.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    UpdateUI(Value, isConnected);
                });
            }
        }

        protected override async void NotifyPropertyChanged(string propertyName = "")
        {
            base.NotifyPropertyChanged(propertyName);

            if (UI != null && AdditionalUI != null && Owner != null)
            {
                await Owner.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    UpdateUI(Value, true);
                });
            }
        }

        public void SetDisconnectedState()
        {
            if (UI != null && AdditionalUI != null && Owner != null)
            {
                var _ = Owner.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    UpdateUI(0, false);
                });
            }
        }

        public void UpdateUI(int status, bool isConnected)
        {
            if (!isConnected)
            {
                UI.Background = new SolidColorBrush(OfflineColor);
                UI.BorderBrush = new SolidColorBrush(OfflineBorderColor);
                AdditionalUI.Text = "OFFLINE";
                AdditionalUI.Foreground = new SolidColorBrush(OfflineTextColor);
                if (subtitleText != null)
                {
                    subtitleText.Text = "Helper process is not running or disconnected";
                }
            }
            else
            {
                switch (status)
                {
                    case 2: // Elevated
                        UI.Background = new SolidColorBrush(ElevatedColor);
                        UI.BorderBrush = new SolidColorBrush(ElevatedBorderColor);
                        AdditionalUI.Text = "ELEVATED";
                        AdditionalUI.Foreground = new SolidColorBrush(WhiteColor);
                        if (subtitleText != null)
                        {
                            subtitleText.Text = "Running with Administrator privileges";
                        }
                        break;
                    case 1: // Standard
                        UI.Background = new SolidColorBrush(StandardColor);
                        UI.BorderBrush = new SolidColorBrush(StandardColor);
                        AdditionalUI.Text = "STANDARD";
                        AdditionalUI.Foreground = new SolidColorBrush(WhiteColor);
                        if (subtitleText != null)
                        {
                            subtitleText.Text = "Running without elevation (limited hook access)";
                        }
                        break;
                    case -1: // Not installed
                        UI.Background = new SolidColorBrush(OfflineColor);
                        UI.BorderBrush = new SolidColorBrush(OfflineBorderColor);
                        AdditionalUI.Text = "NOT INSTALLED";
                        AdditionalUI.Foreground = new SolidColorBrush(OfflineTextColor);
                        if (subtitleText != null)
                        {
                            subtitleText.Text = "RivaTuner Statistics Server is not installed";
                        }
                        break;
                    case 0: // Offline
                    default:
                        UI.Background = new SolidColorBrush(OfflineColor);
                        UI.BorderBrush = new SolidColorBrush(OfflineBorderColor);
                        AdditionalUI.Text = "OFFLINE";
                        AdditionalUI.Foreground = new SolidColorBrush(OfflineTextColor);
                        if (subtitleText != null)
                        {
                            subtitleText.Text = "RivaTuner Statistics Server is not running";
                        }
                        break;
                }
            }
        }

        protected override bool ShouldSendNotifyMessage()
        {
            return false;
        }
    }
}
