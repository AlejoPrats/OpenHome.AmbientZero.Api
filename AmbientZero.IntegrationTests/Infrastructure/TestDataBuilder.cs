using AmbientZero.Data;
using AmbientZero.Data.Constants;
using AmbientZero.Data.Entities;
using AmbientZero.Service.Constants;
using AmbientZero.Service.Interfaces;
using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Models.Result;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AmbientZero.Tests.Integration.Infrastructure;

/// <summary>
/// Data helpers for integration tests. Two kinds of operations:
///   - Update* — seeded by migrations (Admin user, ApplicationSettings).
///     These rows always exist after startup; we mutate them, never create them.
///   - Create* / Push* — runtime tables (DeviceInformation, SensorSetting,
///     MeasurementLog). These start empty.
/// </summary>
public sealed class TestDataBuilder
{
    private readonly CustomWebApplicationFactory _factory;

    public TestDataBuilder(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Activates the seeded Admin user with the given password. The seed creates
    /// Username="Admin", Password="", IsActive=false — this sets a real PBKDF2
    /// hash and flips IsActive so AuthService.AuthUser succeeds.
    /// </summary>
    public async Task ActivateAdminAsync(string password = "Password123!")
    {
        using var context = _factory.CreateDbContext();

        var admin = await context.Users
            .SingleAsync(u => u.Username == ApplicationSettingsConstants.AdminUsername);

        var hasher = new PasswordHasher<string>();
        admin.Password = hasher.HashPassword(admin.Username, password);
        admin.IsActive = true;
        admin.UpdatedOn = DateTime.UtcNow;

        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Sets ApplicationSecurity to a specific Security value. Default seed is
    /// Security.Settings ("1"). Set to Security.None ("0") to make
    /// ProtectionHandler succeed for every request without a JWT.
    /// </summary>
    public async Task SetApplicationSecurityAsync(Security mode)
    {
        using var context = _factory.CreateDbContext();

        var setting = await context.ApplicationSettings
            .SingleAsync(s => s.SettingName == ApplicationSettingsConstants.ApplicationSecurity);

        setting.SettingValue = ((int)mode).ToString();
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Marks onboarding setup as finished so OnboardingController's guards stop
    /// returning Forbid. Mirrors what FinishOnboardingSetup does server-side.
    /// </summary>
    public async Task CompleteOnboardingSetupAsync()
    {
        using var context = _factory.CreateDbContext();

        var setting = await context.ApplicationSettings
            .SingleAsync(s => s.SettingName == ApplicationSettingsConstants.IsFirstRunSetup);

        setting.SettingValue = "0";
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Creates a device + measurement through <see cref="IMeasurmentService"/>.
    /// The service creates SensorSetting first, then DeviceInformation (FK order),
    /// and leaves DeviceVirtualName null — matching what happens on a real
    /// device's first push. Use this when a test needs a sensor to exist but
    /// is not exercising the HTTP PUT /AmbientTemperature endpoint itself.
    /// </summary>
    public AddMeasurementResult CreateDeviceThroughPipeline(
        string? deviceId = null,
        float temperature = 22.0f,
        int? adcReading = 30000,
        string? version = "1.0.0",
        bool? isSignaling = false)
    {
        using var scope = _factory.Services.CreateScope();
        var measurementService = scope.ServiceProvider.GetRequiredService<IMeasurmentService>();

        var request = new MeasurementRequest
        {
            // "D" format — matches Guid.NewGuid().ToString() inside MeasurmentService.
            DeviceId = deviceId ?? Guid.NewGuid().ToString(),
            Temperature = temperature,
            ADCReading = adcReading!.Value,
            Version = version,
            IsSignaling = isSignaling!.Value
        };

        return measurementService.AddNewMeasurement(request);
    }

    /// <summary>
    /// Sends the actual HTTP PUT /AmbientTemperature call and returns the
    /// deserialized result. Use this when testing the endpoint itself
    /// (provisioning handshake, ShouldTurnLightOn behavior, etc.).
    ///
    /// Reminder: result.DeviceId is non-empty only when the input DeviceId was
    /// null/empty (new-device provisioning). For an existing device the response
    /// leaves DeviceId empty and the Pico is expected to keep its own id.
    /// </summary>
    public async Task<AddMeasurementResult?> PushMeasurementViaHttpAsync(
        HttpClient client,
        MeasurementRequest request)
    {
        var response = await client.PutAsJsonAsync("/AmbientTemperature", request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<AddMeasurementResult>();
    }

    /// <summary>
    /// Adds a measurement at a specific timestamp. Needed for day-boundary
    /// and rising/descending tests since AddNewMeasurement always stamps
    /// DateTime.UtcNow. The device must already exist (FK).
    /// </summary>
    public async Task AddMeasurementAtDateAsync(string deviceId, float temperature, DateTime utcDate)
    {
        using var context = _factory.CreateDbContext();

        context.Measurements.Add(new MeasurementLog
        {
            DeviceId = deviceId,
            Temperature = temperature,
            Date = utcDate
        });

        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Mutates the SensorSetting created by AddNewMeasurement. Use for Color,
    /// IsLightOnSchedule, DisableStartTime, DisableEndTime, or toggling
    /// IsLightEnabled. Note: UpdateSensorSettings endpoint preserves TimeOnly?
    /// values across a disable (by design), so tests that want a specific time
    /// window pre-set should use this helper to establish the state.
    /// </summary>
    public async Task UpdateSensorSettingAsync(string deviceId, Action<SensorSetting> mutate)
    {
        using var context = _factory.CreateDbContext();

        var setting = await context.SensorSettings
            .SingleAsync(s => s.DeviceId == deviceId);

        mutate(setting);
        await context.SaveChangesAsync();
    }

    public async Task UpdateDeviceVirtualNameAsync(string deviceId, string virtualName)
    {
        using var context = _factory.CreateDbContext();

        var device = await context.Devices
            .SingleAsync(d => d.DeviceId == deviceId);

        device.DeviceVirtualName = virtualName;
        await context.SaveChangesAsync();
    }

    // ─────────────────────────────────────────────────────────────
    //  Isolation
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Clears the runtime tables (empty after migrations) without touching
    /// seeded rows. Call from IAsyncLifetime.InitializeAsync in test classes
    /// that create devices/measurements so tests in the same class don't
    /// collide.
    /// </summary>
    public async Task ResetRuntimeDataAsync()
    {
        using var context = _factory.CreateDbContext();

        await context.Measurements.ExecuteDeleteAsync();
        await context.Devices.ExecuteDeleteAsync();
        await context.SensorSettings.ExecuteDeleteAsync();
        await context.MigrationReferences.ExecuteDeleteAsync();
    }
}