using AmbientZero.Service.Constants;

namespace AmbientZero.Service.Models.Response
{
    public class AccessPointSettingsResponse
    {
        public string AccessPointName { get; set; }
        public AccessPointAuthMethod AccessPointSecurity { get; set; }
        public int AccessPointChannel { get; set; }
    }
}
