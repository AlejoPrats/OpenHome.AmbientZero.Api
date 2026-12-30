using AmbientZero.Service.Interfaces;
using AmbientZero.Service.Services;
using Coravel.Invocable;

namespace AmbientZero.Api.ScheduledTasks
{
    public class VersionCheckJob : IInvocable
    {
        private readonly IVersioningService _versioningService;
        public VersionCheckJob(IVersioningService versioningService)
        { 
            _versioningService = versioningService ?? throw new ArgumentNullException(nameof(versioningService));
        }


        public async Task Invoke()
        {
            await _versioningService.UpdateRemoteVersion(true);
        }
    }
}
