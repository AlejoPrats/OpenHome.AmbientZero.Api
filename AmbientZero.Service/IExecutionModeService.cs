namespace AmbientZero.Service
{
    public interface IExecutionModeService
    {
        void GenerateBackup(IServiceProvider services);
        void ImportBackup(IServiceProvider services);
    }
}
