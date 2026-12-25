namespace AmbientZero.Service.Models.Response
{
    public class BackupFileResponse
    {
        public string Filename { get; set; }
        public Stream BackupStream { get; set; }
    }
}
