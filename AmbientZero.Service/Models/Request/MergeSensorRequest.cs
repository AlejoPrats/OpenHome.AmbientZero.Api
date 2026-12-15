namespace AmbientZero.Service.Models.Request
{
    public class MergeSensorRequest
    {
        public Guid OriginDeviceId { get; set; }
        public Guid DestinyDeviceId { get; set; }
    }
}
