using AmbientZero.Data.Entities;

namespace AmbientZero.Data.Interfaces
{
    public interface IBackupRepository
    {
        IEnumerable<DeviceInformation>? GetDevicesInformation();
        IEnumerable<DeviceInformation>? GetDeviceInformationById(string[] deviceIds);
        IEnumerable<MeasurementLog>? GetMeasurements(string[] deviceIds, int skip, int take);
        int GetMeasurementsCount(string[] deviceIds);
        void ExecuteSqlRaw(string sql);
    }
}
