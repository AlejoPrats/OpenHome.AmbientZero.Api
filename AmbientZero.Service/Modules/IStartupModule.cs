using Microsoft.Extensions.DependencyInjection;

namespace AmbientZero.Service.Modules
{
    public interface IStartupModule
    {
        void AddDbContext(IServiceCollection services);
        void ValidateMigrations(IServiceProvider services);
        void GenerateBackup(IServiceProvider services);
        void ImportBackup(IServiceProvider services);
    }
}
