using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Models.Result;
using AmbientZero.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace AmbientZero.Tests.Integration.Features.Sensors;

public class SensorControllerTests : IntegrationTestBase, IAsyncLifetime
{
    public SensorControllerTests(CustomWebApplicationFactory factory) : base(factory) { }

    public ValueTask InitializeAsync() => new ValueTask(Builder.ResetRuntimeDataAsync());
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async ValueTask GetSensorData_ReturnsSeededSensor_WithComputedFields()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(
            deviceId: deviceId,
            temperature: 22.5f,
            adcReading: 30000,
            version: "1.0.0");
        await Builder.UpdateDeviceVirtualNameAsync(deviceId, "Living Room");

        await AuthenticateAsAdminAsync();

        var sensors = await Client.GetFromJsonAsync<List<SensorInformationResult>>("/Sensor/GetSensorData");

        Assert.NotNull(sensors);
        var sensor = Assert.Single(sensors!);
        Assert.Equal(deviceId, sensor.DeviceId);
        Assert.Equal("Living Room", sensor.DeviceVirtualName);
        Assert.Equal(30000, sensor.RawADCReading);
        Assert.Equal(71, sensor.BatteryPercentage);
        Assert.False(sensor.IsMigrated);
        Assert.Equal(72.5f, sensor.LastReadingValue!.Value, precision: 3);
        Assert.Equal(Service.Enums.TemperatureTendency.NoData, sensor.TemperatureTendency);
        Assert.NotNull(sensor.SensorSetting);
        Assert.True(sensor.SensorSetting.IsLightEnabled);
        Assert.False(sensor.SensorSetting.IsScheduled);
    }

    [Fact]
    public async Task GetSensorData_RisingTendency_IsReported()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId, temperature: 20f);
        await Builder.AddMeasurementAtDateAsync(deviceId, 21f, DateTime.UtcNow.AddMinutes(-40));
        await Builder.AddMeasurementAtDateAsync(deviceId, 22f, DateTime.UtcNow.AddMinutes(-30));
        await Builder.AddMeasurementAtDateAsync(deviceId, 23f, DateTime.UtcNow.AddMinutes(-20));
        await Builder.AddMeasurementAtDateAsync(deviceId, 24f, DateTime.UtcNow.AddMinutes(-10));
        await Builder.AddMeasurementAtDateAsync(deviceId, 25f, DateTime.UtcNow);

        await AuthenticateAsAdminAsync();

        var sensors = await Client.GetFromJsonAsync<List<SensorInformationResult>>("/Sensor/GetSensorData");
        var sensor = Assert.Single(sensors!);
        Assert.Equal(Service.Enums.TemperatureTendency.Rising, sensor.TemperatureTendency);
    }

    [Fact]
    public async Task GetSensorById_Existing_ReturnsSensor()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId, temperature: 19f);

        int sensorId;
        using (var context = Factory.CreateDbContext())
        {
            sensorId = (await context.Devices.SingleAsync(d => d.DeviceId == deviceId)).Id;
        }

        await AuthenticateAsAdminAsync();

        var sensor = await Client.GetFromJsonAsync<SensorInformationResult>($"/Sensor/GetSensorById?sensorId={sensorId}");
        Assert.NotNull(sensor);
        Assert.Equal(deviceId, sensor!.DeviceId);
    }

    [Fact]
    public async Task GetSensorById_Missing_Returns404()
    {
        await AuthenticateAsAdminAsync();

        var response = await Client.GetAsync("/Sensor/GetSensorById?sensorId=99999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateSensorName_Valid_Returns202_AndUpdatesDb()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId);
        await AuthenticateAsAdminAsync();

        var response = await Client.PatchAsJsonAsync("/Sensor/UpdateSensorName",
            new UpdateNameRequest { DeviceId = deviceId, VirtualName = "Kitchen" });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        using var context = Factory.CreateDbContext();
        var device = await context.Devices.AsNoTracking().SingleAsync(d => d.DeviceId == deviceId);
        Assert.Equal("Kitchen", device.DeviceVirtualName);
    }

    [Fact]
    public async Task UpdateSensorName_Empty_Returns422()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId);
        await AuthenticateAsAdminAsync();

        // SensorService.UpdateSensorVirtualName returns null for empty → controller returns UnprocessableEntity
        var response = await Client.PatchAsJsonAsync("/Sensor/UpdateSensorName",
            new UpdateNameRequest { DeviceId = deviceId, VirtualName = "   " });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task UpdateSensorSettings_DisablingLight_PreservesTimesForLaterRecovery()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId);

        await Builder.UpdateSensorSettingAsync(deviceId, s =>
        {
            s.IsLightOnSchedule = true;
            s.DisableStartTime = new TimeOnly(22, 0);
            s.DisableEndTime = new TimeOnly(6, 0);
        });

        await AuthenticateAsAdminAsync();

        var response = await Client.PatchAsJsonAsync("/Sensor/UpdateSensorSettings",
            new UpdateSettingsRequest
            {
                DeviceId = deviceId,
                IsLightEnabled = false,
                IsScheduled = false,
                DisableStartTime = null,
                DisableEndTime = null
            });
        response.EnsureSuccessStatusCode();

        using var context = Factory.CreateDbContext();
        var setting = await context.SensorSettings.AsNoTracking().SingleAsync(s => s.DeviceId == deviceId);

        Assert.False(setting.IsLightEnabled);
        Assert.False(setting.IsLightOnSchedule);
        Assert.Equal(new TimeOnly(22, 0), setting.DisableStartTime);
        Assert.Equal(new TimeOnly(6, 0), setting.DisableEndTime);
    }

    [Fact]
    public async Task UpdateSensorSettings_ScheduledWithTimes_UpdatesAllFields()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId);

        await AuthenticateAsAdminAsync();

        var response = await Client.PatchAsJsonAsync("/Sensor/UpdateSensorSettings",
            new UpdateSettingsRequest
            {
                DeviceId = deviceId,
                IsLightEnabled = true,
                IsScheduled = true,
                DisableStartTime = new TimeOnly(22, 0),
                DisableEndTime = new TimeOnly(6, 0)
            });
        response.EnsureSuccessStatusCode();

        using var context = Factory.CreateDbContext();
        var setting = await context.SensorSettings.AsNoTracking().SingleAsync(s => s.DeviceId == deviceId);

        Assert.True(setting.IsLightEnabled);
        Assert.True(setting.IsLightOnSchedule);
        Assert.Equal(new TimeOnly(22, 0), setting.DisableStartTime);
        Assert.Equal(new TimeOnly(6, 0), setting.DisableEndTime);
    }

    [Fact]
    public async Task DeleteSensor_RemovesDeviceSettingAndMeasurements()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId);

        int sensorId;
        using (var context = Factory.CreateDbContext())
        {
            sensorId = (await context.Devices.SingleAsync(d => d.DeviceId == deviceId)).Id;
        }

        await AuthenticateAsAdminAsync();

        var response = await Client.DeleteAsync($"/Sensor/DeleteSensor?sensorId={sensorId}");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using (var context = Factory.CreateDbContext())
        {
            Assert.False(await context.Devices.AnyAsync(d => d.DeviceId == deviceId));
            Assert.False(await context.SensorSettings.AnyAsync(s => s.DeviceId == deviceId));
            Assert.False(await context.Measurements.AnyAsync(m => m.DeviceId == deviceId));
        }
    }

    [Fact]
    public async Task MergeSensors_TransfersOriginSettingsAndMeasurements_DeletesOrigin()
    {
        var originId = Guid.NewGuid();
        var destinyId = Guid.NewGuid();

        Builder.CreateDeviceThroughPipeline(deviceId: originId.ToString(), temperature: 18f);
        Builder.CreateDeviceThroughPipeline(deviceId: destinyId.ToString(), temperature: 24f);

        // Origin has non-default settings; destiny is at pipeline defaults.
        await Builder.UpdateSensorSettingAsync(originId.ToString(), s =>
        {
            s.IsLightEnabled = true;
            s.IsLightOnSchedule = true;
            s.DisableStartTime = new TimeOnly(22, 0);
            s.DisableEndTime = new TimeOnly(6, 0);
            s.Color = "#ff0000";
        });

        await AuthenticateAsAdminAsync();

        // Route is "MergeSesnor" (typo preserved in source — use as-is)
        var response = await Client.PostAsJsonAsync("/Sensor/MergeSesnor",
            new MergeSensorRequest { OriginDeviceId = originId, DestinyDeviceId = destinyId });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        using var context = Factory.CreateDbContext();

        // Origin fully gone
        Assert.False(await context.Devices.AnyAsync(d => d.DeviceId == originId.ToString()));
        Assert.False(await context.SensorSettings.AnyAsync(s => s.DeviceId == originId.ToString()));

        // Destiny's setting absorbed origin's values
        var destinySetting = await context.SensorSettings.AsNoTracking()
            .SingleAsync(s => s.DeviceId == destinyId.ToString());
        Assert.True(destinySetting.IsLightEnabled);
        Assert.True(destinySetting.IsLightOnSchedule);
        Assert.Equal(new TimeOnly(22, 0), destinySetting.DisableStartTime);
        Assert.Equal(new TimeOnly(6, 0), destinySetting.DisableEndTime);
        Assert.Equal("#ff0000", destinySetting.Color);

        // Origin's measurement is now under destiny (destiny's own + the merged one)
        Assert.Equal(2, await context.Measurements.CountAsync(m => m.DeviceId == destinyId.ToString()));
        Assert.Equal(0, await context.Measurements.CountAsync(m => m.DeviceId == originId.ToString()));

        // Destiny's DeviceInformation identity is preserved (name set after creation, e.g.)
        var destinyDevice = await context.Devices.AsNoTracking()
            .SingleAsync(d => d.DeviceId == destinyId.ToString());
        Assert.Equal("1.0.0", destinyDevice.Version);
    }

    [Fact]
    public async Task UpdateSensorName_ClearsIsSignaling()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId, isSignaling: true);
        await AuthenticateAsAdminAsync();

        await Client.PatchAsJsonAsync("/Sensor/UpdateSensorName",
            new UpdateNameRequest { DeviceId = deviceId, VirtualName = "Den" });

        using var context = Factory.CreateDbContext();
        var device = await context.Devices.AsNoTracking().SingleAsync(d => d.DeviceId == deviceId);
        Assert.False(device.IsSignaling);
        Assert.Equal("Den", device.DeviceVirtualName);
    }
}