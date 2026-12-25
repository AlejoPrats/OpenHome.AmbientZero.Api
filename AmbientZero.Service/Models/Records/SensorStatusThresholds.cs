using System;
using System.Collections.Generic;
using System.Text;

namespace AmbientZero.Service.Models.Records
{
    public sealed record SensorStatusThresholds
    {
        public TimeSpan ReportInterval { get; init; } = TimeSpan.FromMinutes(20);
        public int MissedReportsForStale { get; init; } = 3;
        public double OverdueToleranceFactor { get; init; } = 1.0;
        public double LowBatteryPercentage { get; init; } = 10;
        public double CriticalBatteryPercentage { get; init; } = 5;
        public TimeSpan OverdueAfter() =>
            TimeSpan.FromTicks((long)(ReportInterval.Ticks * MissedReportsForStale * OverdueToleranceFactor));
    }
}
