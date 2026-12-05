using AmbientZero.Data.Entities;
using AmbientZero.Data.Interfaces;
using AmbientZero.Data.Repositories;
using AmbientZero.Data.Transactions;
using AmbientZero.Service.Models.Options;
using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Services;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace AmbientZero.Service.Tests.Services;

public class SensorServiceTests
{
    protected readonly IMeasurmentLogRepository _measurementRepository;
    protected readonly IDeviceInformationRepository _deviceInformationRepository;
    protected readonly ISensorSettingRepository _sensorSettingRepository;
    protected readonly IApplicationSettingRepository _applicationSettingRepository;
    protected readonly ITransactionScope _transactionScope;

    protected readonly SensorService _sut;

    public SensorServiceTests()
    {
        _measurementRepository =
        Substitute.For<IMeasurmentLogRepository>();

        _deviceInformationRepository =
        Substitute.For<IDeviceInformationRepository>();

        _sensorSettingRepository =
        Substitute.For<ISensorSettingRepository>();

        _applicationSettingRepository =
        Substitute.For<IApplicationSettingRepository>();

        _transactionScope =
        Substitute.For<ITransactionScope>();

        var batteryInfoOptions =
        Options.Create(new BatteryInfo());

        _sut = new SensorService(
        _measurementRepository,
        _deviceInformationRepository,
        _sensorSettingRepository,
        _applicationSettingRepository,
        _transactionScope,
        batteryInfoOptions);
    }

    [Fact]
    public void UpdateSensorVirtualName_ShouldReturnNull_WhenNameIsWhitespace()
    {
        // Act

        var result = _sut.UpdateSensorVirtualName(
            "sensor-1",
            "   ");

        // Assert

        Assert.Null(result);

        _deviceInformationRepository
            .DidNotReceive()
            .UpdateSensorVirtualName(
                Arg.Any<string>(),
                Arg.Any<string>());
    }

    [Fact]
    public void ShouldTurnLightOn_ShouldReturnFalse_WhenLightIsDisabled()
    {
        // Arrange

        _sensorSettingRepository
            .GetSensorSettingForSensor("sensor-1")
            .Returns(new SensorSetting
            {
                IsLightEnabled = false
            });

        // Act

        var result = _sut.ShouldTurnLightOn("sensor-1");

        // Assert

        Assert.False(result);
    }

    [Fact]
    public void ShouldTurnLightOn_ShouldReturnTrue_WhenLightEnabledWithoutSchedule()
    {
        // Arrange

        _sensorSettingRepository
            .GetSensorSettingForSensor("sensor-1")
            .Returns(new SensorSetting
            {
                IsLightEnabled = true,
                IsLightOnSchedule = false
            });

        // Act

        var result = _sut.ShouldTurnLightOn("sensor-1");

        // Assert

        Assert.True(result);
    }

    [Fact]
    public void UpdateSensorVirtualName_ShouldCallRepository_WhenNameIsValid()
    {
        // Arrange

        _deviceInformationRepository
            .UpdateSensorVirtualName(
                "sensor-1",
                "Kitchen")
            .Returns(123);

        // Act

        var result = _sut.UpdateSensorVirtualName(
            "sensor-1",
            "Kitchen");

        // Assert

        Assert.Equal(123, result);

        _deviceInformationRepository
            .Received(1)
            .UpdateSensorVirtualName(
                "sensor-1",
                "Kitchen");
    }

    [Fact]
    public void UpdateSensorSettings_ShouldDisableSchedule_WhenLightIsDisabled()
    {
        // Arrange

        var request = new UpdateSettingsRequest
        {
            DeviceId = "sensor-1",
            IsLightEnabled = false,
            IsScheduled = true,
            DisableStartTime = new TimeOnly(8, 0),
            DisableEndTime = new TimeOnly(18, 0)
        };

        SensorSetting? capturedSetting = null;

        _sensorSettingRepository
            .When(x => x.UpdaterSensorSetting(Arg.Any<SensorSetting>()))
            .Do(x => capturedSetting = x.Arg<SensorSetting>());

        // Act

        _sut.UpdateSensorSettings(request);

        // Assert

        Assert.NotNull(capturedSetting);

        Assert.False(capturedSetting!.IsLightEnabled);

        Assert.False(capturedSetting.IsLightOnSchedule);

        Assert.Null(capturedSetting.DisableStartTime);

        Assert.Null(capturedSetting.DisableEndTime);
    }

    [Fact]
    public void UpdateSensorSettings_ShouldDisableSchedule_WhenScheduledWithoutRange()
    {
        // Arrange

        var request = new UpdateSettingsRequest
        {
            DeviceId = "sensor-1",
            IsLightEnabled = true,
            IsScheduled = true,
            DisableStartTime = null,
            DisableEndTime = null
        };

        SensorSetting? capturedSetting = null;

        _sensorSettingRepository
            .When(x => x.UpdaterSensorSetting(Arg.Any<SensorSetting>()))
            .Do(x => capturedSetting = x.Arg<SensorSetting>());

        // Act

        _sut.UpdateSensorSettings(request);

        // Assert

        Assert.NotNull(capturedSetting);

        Assert.False(capturedSetting!.IsLightOnSchedule);

        Assert.Null(capturedSetting.DisableStartTime);

        Assert.Null(capturedSetting.DisableEndTime);
    }

    [Fact]
    public void MergeSensors_ShouldMergeSensors_WhenOriginExists()
    {
        // Arrange

        var request = new MergeSensorRequest
        {
            OriginDeviceId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            DestinyDeviceId = Guid.Parse("22222222-2222-2222-2222-222222222222")
        };

        var sensor = new DeviceInformation
        {
            Id = 10,
            DeviceId = request.OriginDeviceId.ToString(),
            Settings = new SensorSetting
            {
                Id = 5,
                DeviceId = request.OriginDeviceId.ToString()
            }
        };

        _deviceInformationRepository
            .GetSensorByDeviceId(request.OriginDeviceId.ToString())
            .Returns(sensor);

        _transactionScope
            .When(x => x.Execute(Arg.Any<Action>()))
            .Do(x =>
            {
                var action = x.Arg<Action>();
                action();
            });

        // Act

        var result = _sut.MergeSensors(request);

        // Assert

        Assert.True(result);

        _sensorSettingRepository
            .Received(1)
            .UpdaterSensorSetting(Arg.Any<SensorSetting>());

        _measurementRepository
            .Received(1)
            .MergeSensorsMeasurements(
                request.OriginDeviceId.ToString(),
                request.DestinyDeviceId.ToString());

        _sensorSettingRepository
            .Received(1)
            .DeleteSensorSettings(5);

        _deviceInformationRepository
            .Received(1)
            .DeleteSensor(10);
    }

    [Fact]
    public void MergeSensors_ShouldReturnFalse_WhenOriginSensorDoesNotExist()
    {
        // Arrange

        var request = new MergeSensorRequest
        {
            OriginDeviceId = Guid.NewGuid(),
            DestinyDeviceId = Guid.NewGuid()
        };

        _deviceInformationRepository
            .GetSensorByDeviceId(request.OriginDeviceId.ToString())
            .Returns((DeviceInformation?)null);

        // Act

        var result = _sut.MergeSensors(request);

        // Assert

        Assert.False(result);

        _transactionScope
            .DidNotReceive()
            .Execute(Arg.Any<Action>());
    }

    [Fact]
    public void DeleteSensor_ShouldDeleteAllRelatedData()
    {
        // Arrange

        var sensor = new DeviceInformation
        {
            Id = 10,
            DeviceId = "sensor-1",
            Settings = new SensorSetting
            {
                Id = 7
            }
        };

        _deviceInformationRepository
            .GetSensorById(10)
            .Returns(sensor);

        // Act

        _sut.DeleteSensor(10);

        // Assert

        _deviceInformationRepository
            .Received(1)
            .DeleteSensor(10);

        _sensorSettingRepository
            .Received(1)
            .DeleteSensorSettings(7);

        _measurementRepository
            .Received(1)
                .DeleteSensorMeasurements("sensor-1");
    }
}