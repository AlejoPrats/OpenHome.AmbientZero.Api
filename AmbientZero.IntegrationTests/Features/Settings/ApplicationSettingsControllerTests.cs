using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Models.Result;
using AmbientZero.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace AmbientZero.Tests.Integration.Features.Settings;

public class ApplicationSettingsControllerTests : IntegrationTestBase, IAsyncLifetime
{
    public ApplicationSettingsControllerTests(CustomWebApplicationFactory factory) : base(factory) { }

    public async ValueTask InitializeAsync()
    {
        // Restore seeds in case a test mutated them
        using var context = Factory.CreateDbContext();

        var tz = await context.ApplicationSettings.SingleAsync(s => s.SettingName == "TimeZone");
        tz.SettingValue = "UTC";

        var unit = await context.ApplicationSettings.SingleAsync(s => s.SettingName == "DefaultUnit");
        unit.SettingValue = "1";

        await context.SaveChangesAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetApplicationSettings_ReturnsSeededValues()
    {
        await AuthenticateAsAdminAsync();

        var result = await Client.GetFromJsonAsync<ApplicationSettingResult>("/ApplicationSettings/GetApplicationSettings");

        Assert.NotNull(result);
        Assert.Equal("UTC", result!.TimeZone);
        Assert.Equal(1, result.DisplayUnit);
    }

    [Fact]
    public async Task SaveApplicationSettings_UpdatesTimeZoneAndDisplayUnit()
    {
        await AuthenticateAsAdminAsync();

        var response = await Client.PutAsJsonAsync("/ApplicationSettings/SaveApplicationSettings",
            new ApplicationSettingsRequest { TimeZone = "America/New_York", DisplayUnit = 0 });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        using var context = Factory.CreateDbContext();
        Assert.Equal("America/New_York",
            (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "TimeZone")).SettingValue);
        Assert.Equal("0",
            (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "DefaultUnit")).SettingValue);
    }

    [Fact]
    public async Task SaveApplicationSettings_UnspecifiedFields_Preserved()
    {
        await AuthenticateAsAdminAsync();

        // TimeZone set, DisplayUnit omitted → only TimeZone changes
        var response = await Client.PutAsJsonAsync("/ApplicationSettings/SaveApplicationSettings",
            new ApplicationSettingsRequest { TimeZone = "Europe/Paris" });
        response.EnsureSuccessStatusCode();

        using var context = Factory.CreateDbContext();
        Assert.Equal("Europe/Paris",
            (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "TimeZone")).SettingValue);
        Assert.Equal("1",
            (await context.ApplicationSettings.SingleAsync(s => s.SettingName == "DefaultUnit")).SettingValue);
    }
}