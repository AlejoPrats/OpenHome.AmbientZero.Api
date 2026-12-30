using System;
using System.Collections.Generic;
using System.Text;

namespace AmbientZero.Service.Enums
{
    [Flags]
    public enum SensorStatus
    {
        None = 0,
        Reporting = 1 << 0,
        Stale = 1 << 1,
        LowBattery = 1 << 2,
        CriticalBattery = 1 << 3,
        Signaling = 1 << 4,
        NoBattery = 1 << 5,
        Migrated = 1 << 6
    }
}
