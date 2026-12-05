using Shared.Enums;
using System;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.RTSS
{
    internal class StopRTSSProperty : HelperProperty<bool, RTSSManager>
    {
        public StopRTSSProperty(RTSSManager inManager) : base(false, null, Function.StopRTSS, inManager)
        {
        }

        public override bool ShouldSync() => false;

        protected override bool ShouldSendNotifyMessage() => false;

        public override bool SetValue(object newValue, long updatedTime = 0)
        {
            Logger.Info($"StopRTSSProperty SetValue called with: {newValue}");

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
                Manager?.ExecuteStopRTSS();
            }

            return base.SetValue(false, updatedTime);
        }
    }
}
