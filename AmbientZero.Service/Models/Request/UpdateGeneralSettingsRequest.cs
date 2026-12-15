namespace AmbientZero.Service.Models.Request
{
    public class UpdateGeneralSettingsRequest
    {
        public bool CheckForUpdatesEnabled { get; set; }
        public bool AutomaticUpdatesEnabled { get; set; }
        public int MaxBatteryValue { get; set; }
        public int MinBatteryValue { get; set; }
    }
}
