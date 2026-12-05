using Shared.Enums;
using System;
using CouchGamingBarHelper.Core;

namespace CouchGamingBarHelper.RTSS
{
    internal class StartRTSSProperty : HelperProperty<bool, RTSSManager>
    {
        public StartRTSSProperty(RTSSManager inManager) : base(false, null, Function.StartRTSS, inManager)
        {
        }

        public override bool ShouldSync() => false;

        protected override bool ShouldSendNotifyMessage() => false;

        public override bool SetValue(object newValue, long updatedTime = 0)
        {
            Logger.Info($"StartRTSSProperty SetValue called with: {newValue}");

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
                Manager?.ExecuteStartRTSS();
            }

            return base.SetValue(false, updatedTime);
        }
    }
}
