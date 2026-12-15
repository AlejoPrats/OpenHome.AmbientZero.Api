using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Models.Response;
using AmbientZero.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace AmbientZero.Tests.Integration.Features.Settings;

public class AdvancedApplicationSettingsControllerTests : IntegrationTestBase,  IAsyncLifetime
{
    public AdvancedApplicationSettingsControllerTests(CustomWebApplicationFactory factory) : base(factory) { }

    public async ValueTask InitializeAsync()
    {
        using var context = Factory.CreateDbContext();

        var settings = new Dictionary<string, string>
        {
            ["CheckForUpdatesEnabled"] = "1",
            ["AutomaticUpdatesEnabled"] = "0",
            ["MaxBatteryAdcReading"] = "36024",
            ["MinBatteryAdcReading"] = "14915",
        };
        foreach (var (name, value) in settings)
        {
            var row = await context.ApplicationSettings.SingleAsync(s => s.SettingName == name);
            row.SettingValue = value;
        }
        await context.SaveChangesAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetAdvancedSettings_ReturnsStructuredSeeds()
    {
        await AuthenticateAsAdminAsync();

        var result = await Client.GetFromJsonAsync<AdvancedSettingsResponse>(
            "/AdvancedApplicationSettings/GetAdvancedSettings");

        Assert.NotNull(result);
        Assert.NotNull(result!.AccessPointSettings);
        Assert.Equal("AmbientZero", result.AccessPointSettings.AccessPointName);
        Assert.Equal(6, result.AccessPointSettings.AccessPointChannel);
        Assert.Equal(0, (int)result.AccessPointSettings.AccessPointSecurity); // Open

        Assert.NotNull(result.GeneralSettings);
        Assert.True(result.GeneralSettings.CheckForUpdatesEnabled);
        Assert.False(result.GeneralSettings.AutomaticUpdatesEnabled);
        Assert.Equal(36024, result.GeneralSettings.MaxBatteryValue);
        Assert.Equal(14915, result.GeneralSettings.MinBatteryValue);

        Assert.NotNull(result.ApplicationSecurity);
        Assert.Equal(1, (int)result.ApplicationSecurity.ApplicationSecurity); // Settings
        Assert.Equal("devpass", result.ApplicationSecurity.SshPassword);
    }

    [Fact]
    public async Task UpdateGeneralSettings_UpdatesBatteryAndUpdateFlags()
    {
        await AuthenticateAsAdminAsync();

        var response = await Client.PatchAsJsonAsync(
            "/AdvancedApplicationSettings/UpdateGeneralSettings",
            new UpdateGeneralSettingsRequest
            {
                CheckForUpdatesEnabled = false,
                AutomaticUpdatesEnabled = true,
                MaxBatteryValue = 37000,
                MinBatteryValue = 15000
            });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        using var context = Factory.CreateDbContext();
        Assert.Equal("0",
            (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "CheckForUpdatesEnabled")).SettingValue);
        Assert.Equal("1",
            (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "AutomaticUpdatesEnabled")).SettingValue);
        Assert.Equal("37000",
            (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "MaxBatteryAdcReading")).SettingValue);
        Assert.Equal("15000",
            (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "MinBatteryAdcReading")).SettingValue);
    }
}