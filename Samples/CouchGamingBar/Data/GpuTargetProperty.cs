using Shared.Enums;
using System;
using System.Threading.Tasks;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace CouchGamingBar.Data
{
    internal class GpuTargetProperty : WidgetPropertyWithAdditionalUI<int, Button, Button>
    {
        public GpuTargetProperty(Button inDiscreteButton, Button inIntegratedButton, Page inOwner)
            : base(0, Function.Settings_GpuTarget, inDiscreteButton, inIntegratedButton, inOwner)
        {
        }

        public override bool SetValue(object newValue, long updatedTime = 0)
        {
            var result = base.SetValue(newValue, updatedTime);

            int target = Value;
            if (newValue is int i) target = i;

            if (UI != null && AdditionalUI != null && Owner != null)
            {
                var _ = Owner.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    UpdateUI(target);
                });
            }

            return result;
        }

        public override async Task Sync()
        {
            await base.Sync();
            if (Owner != null)
            {
                await Owner.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    UpdateUI(Value);
                });
            }
        }

        public void UpdateUI(int target)
        {
            if (Owner == null || UI == null || AdditionalUI == null) return;

            if (!Owner.Dispatcher.HasThreadAccess)
            {
                var _ = Owner.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => UpdateUI(target));
                return;
            }

            var activeBrush = new SolidColorBrush(Color.FromArgb(255, 16, 124, 65));         // Xbox Green #107C41
            var activeBorderBrush = new SolidColorBrush(Color.FromArgb(255, 22, 152, 80));   // Emerald Border #169850
            var inactiveBrush = new SolidColorBrush(Color.FromArgb(255, 49, 49, 55));        // Elevated Slate #313137
            var inactiveBorderBrush = new SolidColorBrush(Color.FromArgb(255, 68, 68, 77));  // Subtle Slate Border #44444D
            var whiteBrush = new SolidColorBrush(Colors.White);
            var mutedTextBrush = new SolidColorBrush(Color.FromArgb(255, 208, 208, 216));    // #D0D0D8

            // UI = Discrete Button, AdditionalUI = Integrated Button
            if (target == 0)
            {
                UI.Background = activeBrush;
                UI.BorderBrush = activeBorderBrush;
                UI.Foreground = whiteBrush;
                AdditionalUI.Background = inactiveBrush;
                AdditionalUI.BorderBrush = inactiveBorderBrush;
                AdditionalUI.Foreground = mutedTextBrush;
            }
            else
            {
                UI.Background = inactiveBrush;
                UI.BorderBrush = inactiveBorderBrush;
                UI.Foreground = mutedTextBrush;
                AdditionalUI.Background = activeBrush;
                AdditionalUI.BorderBrush = activeBorderBrush;
                AdditionalUI.Foreground = whiteBrush;
            }
        }
    }
}
