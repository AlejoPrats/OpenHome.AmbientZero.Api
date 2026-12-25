using AmbientZero.Service.Models.Result;

namespace AmbientZero.Service.Models
{
    public class BackupModel
    {
        public List<SensorInformationResult> Sensors { get; set; }
        public List<DeviceMeasurementResult> MeasurementLogs { get; set; }
        public List<SensorSettingResult> SensorSettings { get; set; }
        public IReadOnlyDictionary<string, string> MigrationIds { get; set; }
    }
}
