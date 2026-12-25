using AmbientZero.Service.Models.Response;
using Microsoft.AspNetCore.Http;

namespace AmbientZero.Service.Interfaces
{
    public interface IBackupService
    {
        void GenerateBackup();
        BackupFileResponse? GetFileStream();
        bool GenerateBackupFile(string[]? deviceIds = null);
        Task<bool> BackupFileUpload(IFormFile file);
        void ImportBackup();
        BackupImportResponse ImportBackupFile();
    }
}
