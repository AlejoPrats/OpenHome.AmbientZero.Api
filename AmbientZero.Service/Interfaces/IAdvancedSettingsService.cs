using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Models.Response;

namespace AmbientZero.Service.Interfaces
{
    public interface IAdvancedSettingsService
    {
        AdvancedSettingsResponse? GetAdvancedSettings();
        void UpdateGeneralSettings(UpdateGeneralSettingsRequest request);
        Task UpdateNetworkSettings(UpdateAccessPointRequest request);
    }
}
