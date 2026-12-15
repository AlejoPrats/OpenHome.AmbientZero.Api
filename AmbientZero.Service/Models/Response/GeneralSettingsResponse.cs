namespace AmbientZero.Service.Models.Response
{
    public class GeneralSettingsResponse
    {
        public bool CheckForUpdatesEnabled { get; set; }
        public bool AutomaticUpdatesEnabled { get; set; }
        public int MaxBatteryValue { get; set; }
        public int MinBatteryValue { get; set; }
        public string? LastBackupDate { get; set; }
    }
}
