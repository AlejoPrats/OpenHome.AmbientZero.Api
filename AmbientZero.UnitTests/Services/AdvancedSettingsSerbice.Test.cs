using AmbientZero.Data.Constants;
using AmbientZero.Data.Entities;
using AmbientZero.Data.Interfaces;
using AmbientZero.Data.Transactions;
using AmbientZero.Service.Constants;
using AmbientZero.Service.Interfaces;
using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace AmbientZero.Service.Tests.Services;

public class AdvancedSettingsServiceTests
{
    private readonly IApplicationSettingRepository _applicationSettingRepository;
    private readonly ITransactionScope _transactionScope;
    private readonly ILogger<AdvancedSettingsService> _logger;
    private readonly IBashScriptsService _bashScriptsService;
    private readonly ITimeZoneService _timeZoneService;

    private readonly AdvancedSettingsService _service;

    public AdvancedSettingsServiceTests()
    {
        _applicationSettingRepository = Substitute.For<IApplicationSettingRepository>();
        _transactionScope = Substitute.For<ITransactionScope>();
        _logger = Substitute.For<ILogger<AdvancedSettingsService>>();
        _bashScriptsService = Substitute.For<IBashScriptsService>();
        _timeZoneService = Substitute.For<ITimeZoneService>();

        _service = new AdvancedSettingsService(
            _applicationSettingRepository,
            _transactionScope,
            _logger,
            _bashScriptsService,
            _timeZoneService);
    }

    [Fact]
    public void GetAdvancedSettings_ShouldReturnNull_WhenRepositoryReturnsNull()
    {
        _applicationSettingRepository
            .GetAdvancedApplicationSettings()
            .Returns((IEnumerable<ApplicationSetting>?)null);

        var result = _service.GetAdvancedSettings();

        Assert.Null(result);
    }

    [Fact]
    public void GetAdvancedSettings_ShouldMapSettingsCorrectly()
    {
        _applicationSettingRepository
            .GetAdvancedApplicationSettings()
            .Returns(new List<ApplicationSetting>
            {
                new()
                {
                    SettingName = ApplicationSettingsConstants.AccessPointName,
                    SettingValue = "AmbientZero"
                },
                new()
                {
                    SettingName = ApplicationSettingsConstants.AccessPointSecurity,
                    SettingValue = "1"
                },
                new()
                {
                    SettingName = ApplicationSettingsConstants.AccessPointChannel,
                    SettingValue = "6"
                },
                new()
                {
                    SettingName = ApplicationSettingsConstants.CheckForUpdatesEnabled,
                    SettingValue = "1"
                },
                new()
                {
                    SettingName = ApplicationSettingsConstants.AutomaticUpdatesEnabled,
                    SettingValue = "0"
                },
                new()
                {
                    SettingName = ApplicationSettingsConstants.MaxBatteryAdcReading,
                    SettingValue = "4200"
                },
                new()
                {
                    SettingName = ApplicationSettingsConstants.MinBatteryAdcReading,
                    SettingValue = "3200"
                },
                new()
                {
                    SettingName = ApplicationSettingsConstants.LastBackupDate,
                    SettingValue = "2024-01-01"
                },
                new()
                {
                    SettingName = ApplicationSettingsConstants.ApplicationSecurity,
                    SettingValue = "1"
                },
                new()
                {
                    SettingName = ApplicationSettingsConstants.SshPassword,
                    SettingValue = "secret"
                }
            });

        var result = _service.GetAdvancedSettings();

        Assert.NotNull(result);

        Assert.Equal("AmbientZero",
            result.AccessPointSettings.AccessPointName);

        Assert.Equal(6,
            result.AccessPointSettings.AccessPointChannel);

        Assert.Equal(
            (AccessPointAuthMethod)1,
            result.AccessPointSettings.AccessPointSecurity);

        Assert.True(result.GeneralSettings.CheckForUpdatesEnabled);

        Assert.False(result.GeneralSettings.AutomaticUpdatesEnabled);

        Assert.Equal(
            4200,
            result.GeneralSettings.MaxBatteryValue);

        Assert.Equal(
            3200,
            result.GeneralSettings.MinBatteryValue);

        Assert.Equal(
            "2024-01-01",
            result.GeneralSettings.LastBackupDate);

        Assert.Equal(
            (Security)1,
            result.ApplicationSecurity.ApplicationSecurity);

        Assert.Equal(
            "secret",
            result.ApplicationSecurity.SshPassword);
    }

    [Fact]
    public void UpdateGeneralSettings_ShouldExecuteTransaction()
    {
        var request = new UpdateGeneralSettingsRequest
        {
            CheckForUpdatesEnabled = true,
            AutomaticUpdatesEnabled = false,
            MaxBatteryValue = 4200,
            MinBatteryValue = 3200
        };

        _service.UpdateGeneralSettings(request);

        _transactionScope.Received(1)
            .Execute(Arg.Any<Action>());
    }

    [Fact]
    public async Task UpdateNetworkSettings_ShouldCallConfigureAccessPoint()
    {
        var request = new UpdateAccessPointRequest();

        await _service.UpdateNetworkSettings(request);

        await _bashScriptsService.Received(1)
            .ConfigureAccessPoint(request);
    }
}