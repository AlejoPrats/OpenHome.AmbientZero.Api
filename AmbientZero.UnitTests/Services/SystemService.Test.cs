using AmbientZero.Data.Constants;
using AmbientZero.Data.Entities;
using AmbientZero.Data.Interfaces;
using AmbientZero.Service.Constants;
using AmbientZero.Service.Interfaces;
using AmbientZero.Service.Models;
using AmbientZero.Service.Models.Options;
using AmbientZero.Service.Models.Response;
using AmbientZero.Service.Services;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace AmbientZero.Tests.Unit.Services;

public class SystemServiceTests
{
    private readonly IMeasurmentLogRepository _measurmentLogRepository;
    private readonly IApplicationSettingRepository _applicationSettingRepository;
    private readonly IBashScriptsService _bashScriptsService;
    private readonly IOptions<DefinedPath> _definedPath;
    private readonly IOptions<Filenames> _filenames;

    private readonly SystemService _service;

    public SystemServiceTests()
    {
        _measurmentLogRepository = Substitute.For<IMeasurmentLogRepository>();
        _applicationSettingRepository = Substitute.For<IApplicationSettingRepository>();
        _bashScriptsService = Substitute.For<IBashScriptsService>();
        _definedPath = Options.Create(new DefinedPath
        {
            RamDisk = Path.Combine(Path.GetTempPath(), "ambientzero-unit")
        });
        _filenames = Options.Create(new Filenames
        {
            Timezones = "timezones.json"
        });

        _service = new SystemService(
            _measurmentLogRepository,
            _applicationSettingRepository,
            _bashScriptsService,
            _definedPath,
            _filenames);
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenMeasurementLogRepositoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new SystemService(
                null!,
                _applicationSettingRepository,
                _bashScriptsService,
                _definedPath,
                _filenames));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenApplicationSettingRepositoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new SystemService(
                _measurmentLogRepository,
                null!,
                _bashScriptsService,
                _definedPath,
                _filenames));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenBashScriptsServiceIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new SystemService(
                _measurmentLogRepository,
                _applicationSettingRepository,
                null!,
                _definedPath,
                _filenames));
    }

    [Fact]
    public async Task GetDeviceInformation_ShouldReturnExpectedValues()
    {
        var deviceId = Guid.NewGuid();

        _applicationSettingRepository
            .GetApplicationSettingByKey(ApplicationSettingsConstants.RemoteDeviceId)
            .Returns(new ApplicationSetting
            {
                SettingValue = deviceId.ToString()
            });

        _applicationSettingRepository
            .GetApplicationSettingByKey(ApplicationSettingsConstants.DeviceName)
            .Returns(new ApplicationSetting
            {
                SettingValue = "Ambient Zero"
            });

        _bashScriptsService
            .GetNetworkAdapterStatus("wlan1")
            .Returns("""
            {
                "ip":"192.168.1.10"
            }
            """);

        var result = await _service.GetDeviceInformation();

        Assert.Equal(deviceId, result.DeviceId);
        Assert.Equal("Ambient Zero", result.DeviceName);
        Assert.NotNull(result.NetworkInformation);
    }

    [Fact]
    public async Task FreeRam_ShouldReturnZero_WhenModeIsCache()
    {
        var result = await _service.FreeRam(FreeRamMode.Cache);

        Assert.Equal(0, result);

        await _bashScriptsService
            .Received(1)
            .FreeRam(FreeRamMode.Cache);
    }

    [Fact]
    public async Task ScanWirelessNoise_ShouldReturnNull_WhenScriptReturnsNull()
    {
        _bashScriptsService
            .ScanNetworkNoise()
            .Returns((string?)null);

        var result = await _service.ScanWirelessNoise();

        Assert.Null(result);
    }

    [Fact]
    public async Task ScanWirelessNoise_ShouldDeserializeResult()
    {
        _bashScriptsService
            .ScanNetworkNoise()
            .Returns("""
            {
                "recommendedChannel": 6
            }
            """);

        var result = await _service.ScanWirelessNoise();

        Assert.NotNull(result);
    }
}