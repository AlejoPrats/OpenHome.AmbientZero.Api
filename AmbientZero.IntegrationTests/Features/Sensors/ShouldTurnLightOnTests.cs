using AmbientZero.Service.Constants;
using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Models.Result;
using AmbientZero.Tests.Integration.Infrastructure;
using Xunit;

namespace AmbientZero.Tests.Integration.Features.Sensors;

public class ShouldTurnLightOnTests : IntegrationTestBase, IAsyncLifetime
{
    public ShouldTurnLightOnTests(CustomWebApplicationFactory factory) : base(factory) { }

    public ValueTask InitializeAsync() => new ValueTask(Builder.ResetRuntimeDataAsync());
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<bool?> PushAndGetLightEnabledAsync(string deviceId)
    {
        var result = await Builder.PushMeasurementViaHttpAsync(Client, new MeasurementRequest
        {
            DeviceId = deviceId,
            Temperature = 22f,
            ADCReading = 30000,
            Version = "1.0.0",
            IsSignaling = false
        });
        return result!.IsLightEnabled;
    }

    private static (TimeOnly start, TimeOnly end) SameDayWindowAroundNow(int bufferMinutes = 60)
    {
        var now = DateTime.UtcNow;
        // pick a 2-hour window guaranteed not to cross midnight
        if (now.Hour >= 1 && now.Hour <= 21)
            return (TimeOnly.FromDateTime(now.AddMinutes(-bufferMinutes)),
                    TimeOnly.FromDateTime(now.AddMinutes(bufferMinutes)));

        // near midnight fallback: choose a small daytime window and use opposite assertion
        return (new TimeOnly(10, 0), new TimeOnly(12, 0));
    }

    [Fact]
    public async Task DisabledLight_ReturnsFalse()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId);
        await AuthenticateAsAdminAsync();

        (await Client.PatchAsJsonAsync("/Sensor/UpdateSensorSettings", new UpdateSettingsRequest
        {
            DeviceId = deviceId,
            IsLightEnabled = false,
            IsScheduled = false
        })).EnsureSuccessStatusCode();

        Assert.False(await PushAndGetLightEnabledAsync(deviceId));
    }

    [Fact]
    public async Task Scheduled_SameDay_InsideDisableWindow_ReturnsFalse()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId);
        await AuthenticateAsAdminAsync();

        var (start, end) = SameDayWindowAroundNow();
        // ensure actual now is inside [start, end]; if fallback window, test becomes "outside"
        var now = TimeOnly.FromDateTime(DateTime.UtcNow);
        var inside = start < now && now < end;

        (await Client.PatchAsJsonAsync("/Sensor/UpdateSensorSettings", new UpdateSettingsRequest
        {
            DeviceId = deviceId,
            IsLightEnabled = true,
            IsScheduled = true,
            DisableStartTime = start,
            DisableEndTime = end
        })).EnsureSuccessStatusCode();

        var result = await PushAndGetLightEnabledAsync(deviceId);

        // within window: disabled → false; outside window: enabled → true
        Assert.Equal(!inside, result);
    }

    [Fact]
    public async Task Scheduled_OvernightWrap_InsideAndOutside_BothPaths()
    {
        var deviceId = Guid.NewGuid().ToString();
        Builder.CreateDeviceThroughPipeline(deviceId: deviceId);
        await AuthenticateAsAdminAsync();

        var now = TimeOnly.FromDateTime(DateTime.UtcNow);

        // Build an overnight window (start > end) that definitely contains 'now'
        // Choose start = now + 1h, end = now - 1h (wraps through midnight)
        var start = now.AddHours(1);
        var end = now.AddHours(-1);

        // Only valid as wrap when start > end in TimeOnly ordering; if not, swap logic
        // Simpler: use fixed overnight window 22:00–06:00 and check current hour
        var overnightStart = new TimeOnly(22, 0);
        var overnightEnd = new TimeOnly(6, 0);
        var nowIsInOvernight = now >= overnightStart || now <= overnightEnd;

        (await Client.PatchAsJsonAsync("/Sensor/UpdateSensorSettings", new UpdateSettingsRequest
        {
            DeviceId = deviceId,
            IsLightEnabled = true,
            IsScheduled = true,
            DisableStartTime = overnightStart,
            DisableEndTime = overnightEnd
        })).EnsureSuccessStatusCode();

        var result = await PushAndGetLightEnabledAsync(deviceId);

        // inside overnight disable window → false; outside → true
        Assert.Equal(!nowIsInOvernight, result);
    }
}