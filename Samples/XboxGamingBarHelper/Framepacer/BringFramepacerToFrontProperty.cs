using Shared.Enums;
using System;
using XboxGamingBarHelper.Core;

namespace XboxGamingBarHelper.Framepacer
{
    internal class BringFramepacerToFrontProperty : HelperProperty<bool, FramepacerManager>
    {
        public BringFramepacerToFrontProperty(FramepacerManager inManager) : base(false, null, Function.BringFramepacerToFront, inManager)
        {
        }

        public override bool ShouldSync() => false;

        protected override bool ShouldSendNotifyMessage() => false;

        public override bool SetValue(object newValue, long updatedTime = 0)
        {
            Logger.Info($"BringFramepacerToFrontProperty SetValue called with: {newValue}");

            bool shouldTrigger = false;
            if (newValue is bool b)
            {
                shouldTrigger = b;
            }
            else if (newValue is string s && bool.TryParse(s, out var parsed))
            {
                shouldTrigger = parsed;
            }

            if (shouldTrigger)
            {
                Manager?.ExecuteBringFramepacerToFront();
            }

            return base.SetValue(false, updatedTime);
        }
    }
}
