using AmbientZero.Data.Entities;
using AmbientZero.Data.Interfaces;
using AmbientZero.Service.Interfaces;
using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Services;
using NSubstitute;

namespace AmbientZero.Service.Tests.Services;

public class MeasurementServiceTests
{
    private readonly IMeasurmentLogRepository _measurementRepository;
    private readonly IDeviceInformationRepository _deviceRepository;
    private readonly IApplicationSettingRepository _applicationSettingsRepository;
    private readonly ISensorSettingRepository _sensorSettingsRepository;
    private readonly ITimeZoneService _timeZoneService;

    private readonly MeasurmentService _sut;

    public MeasurementServiceTests()
    {
        _measurementRepository = Substitute.For<IMeasurmentLogRepository>();
        _deviceRepository = Substitute.For<IDeviceInformationRepository>();
        _applicationSettingsRepository = Substitute.For<IApplicationSettingRepository>();
        _sensorSettingsRepository = Substitute.For<ISensorSettingRepository>();
        _timeZoneService = Substitute.For<ITimeZoneService>();

        _sut = new MeasurmentService(
            _measurementRepository,
            _deviceRepository,
            _sensorSettingsRepository,
            _applicationSettingsRepository,
            _timeZoneService);
    }

    [Fact]
    public void AddNewMeasurement_ShouldCreateSensor_WhenSensorDoesNotExist()
    {
        // Arrange

        var request = new MeasurementRequest
        {
            DeviceId = "sensor-new",
            Temperature = 22.5f
        };

        _deviceRepository
            .SensorExists("sensor-new")
            .Returns(false);

        // Act

        _sut.AddNewMeasurement(request);

        // Assert

        _deviceRepository
            .Received(1)
            .AddNewSensor(
                Arg.Is<DeviceInformation>(
                    x => x.DeviceId == "sensor-new"));

        _sensorSettingsRepository
            .Received(1)
            .AddSensorSetting(
                Arg.Is<SensorSetting>(
                    x => x.DeviceId == "sensor-new"
                      && x.IsLightEnabled!.Value));

        _deviceRepository
            .DidNotReceive()
            .UpdateSensorSignal(Arg.Any<DeviceInformation>());

        _measurementRepository
            .Received(1)
            .AddMeasurmentLog(
                Arg.Is<MeasurementLog>(
                    x => x.DeviceId == "sensor-new"
                      && x.Temperature == 22.5f));
    }

    [Fact]
    public void AddNewMeasurement_ShouldUpdateSensor_WhenSensorExists()
    {
        // Arrange

        var request = new MeasurementRequest
        {
            DeviceId = "sensor-existing",
            Temperature = 25.0f,
            IsSignaling = true
        };

        _deviceRepository
            .SensorExists("sensor-existing")
            .Returns(true);

        // Act

        _sut.AddNewMeasurement(request);

        // Assert

        _deviceRepository
            .Received(1)
            .UpdateSensorSignal(
                Arg.Is<DeviceInformation>(
                    x => x.DeviceId == "sensor-existing"
                      && x.IsSignaling!.Value));

        _deviceRepository
            .DidNotReceive()
            .AddNewSensor(Arg.Any<DeviceInformation>());

        _sensorSettingsRepository
            .DidNotReceive()
            .AddSensorSetting(Arg.Any<SensorSetting>());
    }

    [Fact]
    public void AddNewMeasurement_ShouldGenerateDeviceId_WhenMissing()
    {
        // Arrange

        var request = new MeasurementRequest
        {
            DeviceId = string.Empty,
            Temperature = 20
        };

        _deviceRepository
            .SensorExists(Arg.Any<string>())
            .Returns(false);

        // Act

        var result = _sut.AddNewMeasurement(request);

        // Assert

        Assert.False(string.IsNullOrWhiteSpace(result.DeviceId));
        Assert.False(string.IsNullOrWhiteSpace(request.DeviceId));

        _deviceRepository
            .Received(1)
            .AddNewSensor(
                Arg.Is<DeviceInformation>(
                    x => x.DeviceId == request.DeviceId));
    }
}