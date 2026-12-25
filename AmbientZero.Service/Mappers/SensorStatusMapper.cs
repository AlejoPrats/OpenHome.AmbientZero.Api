using AmbientZero.Service.Enums;
using AmbientZero.Service.Models.Records;
using System;
using System.Collections.Generic;
using System.Text;

namespace AmbientZero.Service.Mappers
{
    public static class SensorStatusMapper
    {
        public static SensorStatusResult ToSensorStatusResult(SensorStatusEvaluationResult result)
        {
            var flags = result.Flags;

            var battery =
                (flags & SensorStatus.CriticalBattery) != 0 ? BatteryStatus.Critical :
                (flags & SensorStatus.LowBattery) != 0 ? BatteryStatus.Low :
                (flags & SensorStatus.Reporting) != 0 ? BatteryStatus.Ok :
                                                          BatteryStatus.Unknown;

            var network =
                (flags & SensorStatus.Stale) != 0 ? NetworkStatus.Stale :
                (flags & SensorStatus.Reporting) != 0 ? NetworkStatus.Reporting :
                                                    NetworkStatus.Unknown;

            return new SensorStatusResult(
                Battery: battery,
                Network: network,
                IsSignaling: (flags & SensorStatus.Signaling) != 0,
                Severity: result.Primary);
        }
    }
}
