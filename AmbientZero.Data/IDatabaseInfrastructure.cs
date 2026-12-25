using Microsoft.Extensions.DependencyInjection;

namespace AmbientZero.Data
{
    public interface IDatabaseInfrastructure
    {
        void Register(IServiceCollection services, string connectionString);
        void RunMigrations(IServiceProvider provider);
    }
}
