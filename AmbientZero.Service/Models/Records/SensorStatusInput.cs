using AmbientZero.Service.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace AmbientZero.Service.Models.Records
{
    public readonly record struct SensorStatusInput(
    double BatteryPercentage,
    DateTimeOffset? LastReportAt,
    bool IsMigrated,
    bool IsSignaling);
}
