using AmbientZero.Data.Constants;
using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Models.Result;
using AmbientZero.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace AmbientZero.Tests.Integration.Features.Temperature;

public class AmbientTemperatureControllerTests : IntegrationTestBase, IAsyncLifetime
{
    public AmbientTemperatureControllerTests(CustomWebApplicationFactory factory) : base(factory) { }

    public ValueTask InitializeAsync() => new ValueTask(Builder.ResetRuntimeDataAsync());
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Put_NewDevice_ProvisionsId_AndCreatesSettingDeviceAndLog()
    {
        var request = new MeasurementRequest
        {
            DeviceId = null,
            Temperature = 24.5f,
            ADCReading = 30000,
            Version = "1.0.0",
            IsSignaling = false
        };

        var result = await Builder.PushMeasurementViaHttpAsync(Client, request);

        Assert.NotNull(result);
        // Provisioning handshake: non-empty id tells the Pico to adopt it.
        Assert.False(string.IsNullOrEmpty(result!.DeviceId));
        Assert.True(Guid.TryParse(result.DeviceId, out _));
        Assert.True(result.IsLightEnabled);

        using var context = Factory.CreateDbContext();
        var setting = await context.SensorSettings.SingleAsync(s => s.DeviceId == result.DeviceId);
        var device = await context.Devices.SingleAsync(d => d.DeviceId == result.DeviceId);
        var log = await context.Measurements.SingleAsync(m => m.DeviceId == result.DeviceId);

        Assert.True(setting.IsLightEnabled);
        Assert.Null(setting.IsLightOnSchedule);
        Assert.Null(device.DeviceVirtualName);
        Assert.Equal("1.0.0", device.Version);
        Assert.Equal(30000, device.ADCReading);
        Assert.Equal(24.5f, log.Temperature);
        Assert.True((DateTime.UtcNow - log.Date).Duration() < TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Put_ExistingDevice_ReturnsEmptyId_AndUpdatesSignalFields()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId, temperature: 20f, adcReading: 28000, version: "1.0.0");

        var second = new MeasurementRequest
        {
            DeviceId = deviceId,
            Temperature = 21f,
            ADCReading = 31000,
            Version = "1.0.1",
            IsSignaling = true
        };

        var result = await Builder.PushMeasurementViaHttpAsync(Client, second);

        Assert.NotNull(result);

        // Existing device → empty id → Pico keeps its own id.
        Assert.True(string.IsNullOrEmpty(result!.DeviceId));
        Assert.True(result.IsLightEnabled);

        using var context = Factory.CreateDbContext();
        var device = await context.Devices.SingleAsync(d => d.DeviceId == deviceId);
        Assert.Equal("1.0.1", device.Version);
        Assert.Equal(31000, device.ADCReading);
        Assert.True(device.IsSignaling);
        Assert.Equal(2, await context.Measurements.CountAsync(m => m.DeviceId == deviceId));
    }

    [Fact]
    public async Task Get_WithoutAuth_ReturnsUnauthorized()
    {
        // ApplicationSecurity seed is "1" (Protected). Anonymous → 401/403.
        var response = await Client.GetAsync("/AmbientTemperature");
        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Get_WithAuth_ReturnsSeededDayChart()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId, temperature: 22.5f);
        await Builder.UpdateDeviceVirtualNameAsync(deviceId, "Living Room");

        await AuthenticateAsAdminAsync();

        // Explicit UTC query: TimeZone seed is "UTC", measurements are UtcNow.
        var queryDate = Uri.EscapeDataString(DateTime.UtcNow.ToString("O"));
        var response = await Client.GetAsync($"/AmbientTemperature?dateTime={queryDate}");
        response.EnsureSuccessStatusCode();

        var chart = await response.Content.ReadFromJsonAsync<ChartResult>();
        Assert.NotNull(chart);
        var measurement = Assert.Single(chart!.Measurements);
        Assert.Equal(deviceId, measurement.DeviceId);
        Assert.Equal("Living Room", measurement.SensorVirtualName);
        Assert.Null(measurement.Color);
        Assert.Single(measurement.TemperatureReadings);
        Assert.Equal(22.5f, measurement.TemperatureReadings.First().Temperature);

        // limitValuesDiferential = 0.2f in MeasurmentService
        Assert.Equal(22.5f - 0.2f, chart.MinTemperature, precision: 4);
        Assert.Equal(22.5f + 0.2f, chart.MaxTemperature, precision: 4);
    }

    [Fact]
    public async Task Get_MeasurementOnDifferentDay_IsExcluded()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId, temperature: 22.5f);

        var oldUtc = new DateTime(2024, 3, 10, 12, 0, 0, DateTimeKind.Utc);
        await Builder.AddMeasurementAtDateAsync(deviceId, 18.0f, oldUtc);

        await AuthenticateAsAdminAsync();

        var queryDate = Uri.EscapeDataString(oldUtc.ToString("O"));
        var response = await Client.GetAsync($"/AmbientTemperature?dateTime={queryDate}");
        response.EnsureSuccessStatusCode();

        var chart = await response.Content.ReadFromJsonAsync<ChartResult>();
        Assert.NotNull(chart);
        var measurement = Assert.Single(chart!.Measurements);
        var reading = Assert.Single(measurement.TemperatureReadings);
        Assert.Equal(18.0f, reading.Temperature);
    }
}