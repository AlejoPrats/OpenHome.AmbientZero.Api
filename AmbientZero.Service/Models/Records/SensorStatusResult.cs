using AmbientZero.Service.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace AmbientZero.Service.Models.Records
{
    public sealed record SensorStatusResult(
        BatteryStatus Battery,
        NetworkStatus Network,
        bool IsSignaling,
        bool IsMigrated,
        SensorPrimaryStatus Severity);
}
