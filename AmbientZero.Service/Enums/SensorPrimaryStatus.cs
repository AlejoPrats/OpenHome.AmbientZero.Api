using System;
using System.Collections.Generic;
using System.Text;

namespace AmbientZero.Service.Enums
{
    public enum SensorPrimaryStatus
    {
        Unknown,
        Reporting,
        Stale,
        LowBattery,
        NoBattery
    }
}
