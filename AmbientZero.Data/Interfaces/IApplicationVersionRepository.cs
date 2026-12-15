using AmbientZero.Data.Entities;

namespace AmbientZero.Data.Interfaces
{
    public interface IApplicationVersionRepository
    {
        IEnumerable<ApplicationVersion> GetApplicationVersions();
        void UpdateApplicationVersion(ApplicationVersion version);
    }
}
