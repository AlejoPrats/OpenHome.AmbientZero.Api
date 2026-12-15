using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Models.Response;
using AmbientZero.Service.Models.Result;
using AmbientZero.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace AmbientZero.Tests.Integration.Scenarios;

public class FullApplicationFlowTests : IntegrationTestBase, IAsyncLifetime
{
    public FullApplicationFlowTests(CustomWebApplicationFactory factory) : base(factory) { }

    public async ValueTask InitializeAsync()
    {
        await Builder.ResetRuntimeDataAsync();

        // Reset seeded rows the flow mutates
        using var context = Factory.CreateDbContext();

        (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "IsFirstRunSetup"))
            .SettingValue = "1";
        (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "IsFirstRun"))
            .SettingValue = "1";
        (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "ApplicationSecurity"))
            .SettingValue = "1";
        (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "DefaultUnit"))
            .SettingValue = "1";
        (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "TimeZone"))
            .SettingValue = "UTC";

        var admin = await context.Users.SingleAsync(u => u.Username == "Admin");
        admin.Password = "";
        admin.IsActive = false;

        await context.SaveChangesAsync();

        // Bypass token cache so the login inside the test goes through once
        Factory.CachedAdminToken = null;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Onboard_ThenDeviceProvisions_ThenAdminRenamesAndQueriesChart()
    {
        // 1. Onboarding: fresh install shows setup + tour pending
        var initial = await Client.GetFromJsonAsync<OnboardingValidationResult>("/Onboarding/ValidateOnboarding");
        Assert.True(initial!.IsSetupPending);
        Assert.True(initial.IsApplicationTourPending);

        (await Client.PatchAsync("/Onboarding/SetLanguage?language=en", null)).EnsureSuccessStatusCode();
        (await Client.PatchAsync("/Onboarding/SetUnit?unitId=1", null)).EnsureSuccessStatusCode();
        (await Client.PatchAsync("/Onboarding/SetTimeZone?timezone=UTC", null)).EnsureSuccessStatusCode();
        (await Client.PatchAsync("/Onboarding/SetAdminPassword?password=Password123!", null)).EnsureSuccessStatusCode();
        (await Client.PatchAsync("/Onboarding/FinishOnboardingSetup", null)).EnsureSuccessStatusCode();

        // 2. Device's first-ever push: anonymous, empty id, API assigns
        var deviceResult = await Builder.PushMeasurementViaHttpAsync(Client,
            new MeasurementRequest
            {
                DeviceId = null,
                Temperature = 22f,
                ADCReading = 30000,
                Version = "1.0.0",
                IsSignaling = false
            });

        Assert.NotNull(deviceResult);
        Assert.False(string.IsNullOrEmpty(deviceResult!.DeviceId));
        Assert.True(deviceResult.IsLightEnabled);

        // 3. Admin logs in with the password set during onboarding
        var login = await Client.PostAsJsonAsync("/Auth/Login",
            new LoginRequest { Username = "Admin", Password = "Password123!" });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<LoginResponse>())!.Token;
        Assert.False(string.IsNullOrEmpty(token));
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 4. Admin sees the newly provisioned sensor in the list
        var sensors = await Client.GetFromJsonAsync<List<SensorInformationResult>>("/Sensor/GetSensorData");
        var sensor = Assert.Single(sensors!);
        Assert.Equal(deviceResult.DeviceId, sensor.DeviceId);
        Assert.Equal(30000, sensor.RawADCReading);
        Assert.Equal(71, sensor.BatteryPercentage);           
        Assert.Equal(71.6f, sensor.LastReadingValue!.Value, precision: 3); 

        // 5. Admin renames the sensor
        (await Client.PatchAsJsonAsync("/Sensor/UpdateSensorName",
            new UpdateNameRequest { DeviceId = deviceResult.DeviceId, VirtualName = "Living Room" }))
            .EnsureSuccessStatusCode();

        // 6. Admin sees the sensor renamed in the chart response
        var queryDate = Uri.EscapeDataString(DateTime.UtcNow.ToString("O"));
        var chart = await Client.GetFromJsonAsync<ChartResult>($"/AmbientTemperature?dateTime={queryDate}");
        Assert.NotNull(chart);
        var measurement = Assert.Single(chart!.Measurements);
        Assert.Equal(deviceResult.DeviceId, measurement.DeviceId);
        Assert.Equal("Living Room", measurement.SensorVirtualName);
        Assert.Single(measurement.TemperatureReadings);
        Assert.Equal(22f, measurement.TemperatureReadings.First().Temperature);
    }
}