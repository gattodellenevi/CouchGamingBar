using Shared.Enums;
using System;
using System.Threading.Tasks;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace CouchGamingBar.Data
{
    internal class ActiveGpuProperty : WidgetPropertyWithAdditionalUI<string, TextBlock, TextBlock>
    {
        private readonly Border badgeBorder;

        public ActiveGpuProperty(TextBlock inGpuNameText, TextBlock inBadgeText, Border inBadgeBorder, Page inOwner)
            : base(string.Empty, Function.ActiveGpu, inGpuNameText, inBadgeText, inOwner)
        {
            badgeBorder = inBadgeBorder;
        }

        public override bool SetValue(object newValue, long updatedTime = 0)
        {
            var result = base.SetValue(newValue, updatedTime);

            string data = Value ?? string.Empty;
            if (newValue is string s) data = s;

            if (UI != null && Owner != null)
            {
                var _ = Owner.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    UpdateUI(data);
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
                    UpdateUI(Value ?? string.Empty);
                });
            }
        }

        public void SetDisconnectedState()
        {
            if (Owner == null || UI == null) return;
            var _ = Owner.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                UI.Text = "ACTIVE GPU: Not Connected";
                if (AdditionalUI != null)
                {
                    AdditionalUI.Text = "GPU";
                }
                ApplyVendorBadgeStyle(string.Empty);
            });
        }

        private void ApplyVendorBadgeStyle(string vendor)
        {
            Color bg;
            Color border;
            Color text;

            if (string.Equals(vendor, "Nvidia", StringComparison.OrdinalIgnoreCase))
            {
                bg = Color.FromArgb(255, 29, 38, 18);      // #1D2612 GeForce Banner BG
                border = Color.FromArgb(255, 77, 124, 15); // #4D7C0F GeForce Border
                text = Color.FromArgb(255, 142, 214, 0);   // #8ED600 GeForce Highlight
            }
            else if (string.Equals(vendor, "Amd", StringComparison.OrdinalIgnoreCase))
            {
                bg = Color.FromArgb(255, 43, 22, 24);      // #2B1618 Radeon Banner BG
                border = Color.FromArgb(255, 127, 29, 29); // #7F1D1D Radeon Border
                text = Color.FromArgb(255, 255, 77, 84);   // #FF4D54 Radeon Highlight
            }
            else
            {
                bg = Color.FromArgb(255, 50, 50, 56);      // #323238 Neutral Value Badge
                border = Color.FromArgb(255, 72, 72, 82);  // #484852 Neutral Badge Border
                text = Colors.White;
            }

            if (badgeBorder != null)
            {
                badgeBorder.Background = new SolidColorBrush(bg);
                badgeBorder.BorderBrush = new SolidColorBrush(border);
            }
            if (AdditionalUI != null)
            {
                AdditionalUI.Foreground = new SolidColorBrush(text);
            }
        }

        private void UpdateUI(string data)
        {
            if (Owner == null || UI == null) return;

            if (!Owner.Dispatcher.HasThreadAccess)
            {
                var _ = Owner.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => UpdateUI(data));
                return;
            }

            if (string.IsNullOrWhiteSpace(data))
            {
                UI.Text = "ACTIVE GPU: Detecting...";
                if (AdditionalUI != null)
                {
                    AdditionalUI.Text = "GPU";
                }
                ApplyVendorBadgeStyle(string.Empty);
                return;
            }

            // Expected format: "{gpuName}|{Discrete/Integrated}|{vendor}"
            var parts = data.Split('|');
            string gpuName = parts[0];
            string type = parts.Length > 1 ? parts[1] : "Discrete";
            string vendor = parts.Length > 2 ? parts[2] : string.Empty;

            UI.Text = $"ACTIVE GPU: {gpuName}";
            if (AdditionalUI != null)
            {
                AdditionalUI.Text = $"{type} GPU";
            }
            ApplyVendorBadgeStyle(vendor);
        }

        protected override bool ShouldSendNotifyMessage()
        {
            return false;
        }
    }
}
