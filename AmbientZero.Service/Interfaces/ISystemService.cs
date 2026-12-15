using AmbientZero.Service.Constants;
using AmbientZero.Service.Models.Response;
using AmbientZero.Service.Models.Result;

namespace AmbientZero.Service.Interfaces
{
    public interface ISystemService
    {
        Task<DeviceDescription> GetDeviceInformation();
        Task ScheduleReboot();
        Task<int> FreeRam(FreeRamMode freeRamMode);
        Task<WirelessNoiseScanResult?> ScanWirelessNoise();
        Task<SystemTimeZone[]?> GetTimezones();

    }
}
