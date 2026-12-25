using AmbientZero.Data.Entities;
using AmbientZero.Service.Enums;
using AmbientZero.Service.Models.Records;
using System;
using System.Collections.Generic;
using System.Text;

namespace AmbientZero.Service.Helpers
{
    public static class SensorStatusHelper
    {
        public static SensorStatusEvaluationResult EvaluateStatus(
            SensorStatusInput input, DateTimeOffset now, SensorStatusThresholds t)
        {
            var flags = SensorStatus.None;

            var overdue = (now - input.LastReportAt!.Value) > t.OverdueAfter();
            flags |= overdue ? SensorStatus.Stale : SensorStatus.Reporting;

            var pct = input.BatteryPercentage;
            if (pct < t.CriticalBatteryPercentage) flags |= SensorStatus.CriticalBattery;
            else if (pct < t.LowBatteryPercentage) flags |= SensorStatus.LowBattery;

            if (input.IsSignaling) flags |= SensorStatus.Signaling;

            if ((flags & SensorStatus.CriticalBattery) != 0 ||
                ((flags & SensorStatus.LowBattery) != 0 && (flags & SensorStatus.Stale) != 0))
                flags |= SensorStatus.NoBattery;

            return new SensorStatusEvaluationResult(flags, DerivePrimary(flags));
        }

        private static SensorPrimaryStatus DerivePrimary(SensorStatus f)
        {
            if ((f & SensorStatus.NoBattery) != 0) return SensorPrimaryStatus.NoBattery;
            if ((f & SensorStatus.LowBattery) != 0) return SensorPrimaryStatus.LowBattery;
            if ((f & SensorStatus.Stale) != 0) return SensorPrimaryStatus.Stale;
            if ((f & SensorStatus.Reporting) != 0) return SensorPrimaryStatus.Reporting;
            return SensorPrimaryStatus.Unknown;
        }

        public static TemperatureTendency CalculateTendency(IEnumerable<MeasurementLog> readings, double stabilityThreshold = 0.5)
        {
            if (readings.Count() < 5)
            {
                return TemperatureTendency.NoData;
            }

            var sensorTemperatureDifference = readings.First().Temperature - readings.Last().Temperature;

            if (Math.Abs(sensorTemperatureDifference) <= stabilityThreshold)
            {
                return TemperatureTendency.Stable;
            }

            return sensorTemperatureDifference > 0 ? TemperatureTendency.Descending : TemperatureTendency.Rising;
        }
    }
}
