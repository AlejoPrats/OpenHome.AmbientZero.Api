using AmbientZero.Service.Enums;
using AmbientZero.Service.Models.Records;

namespace AmbientZero.Service.Models.Result
{
    public class SensorInformationResult
    {
        public int Id { get; set; }
        public string DeviceId { get; set; }
        public string? DeviceVirtualName { get; set; }
        public int? RawADCReading { get; set; }
        public int? BatteryPercentage { get; set; }
        public bool? IsSignaling { get; set; }
        public DateTime LastReadingTime { get; set; }
        public float? LastReadingValue { get; set; }
        public TemperatureTendency TemperatureTendency { get; set; }
        public SensorStatusResult SensorStatus { get; set; }
        public bool? IsMigrated { get; set; }
        public string Version { get; set; }
        public SensorSettingResult SensorSetting { get; set; }
    }
}
