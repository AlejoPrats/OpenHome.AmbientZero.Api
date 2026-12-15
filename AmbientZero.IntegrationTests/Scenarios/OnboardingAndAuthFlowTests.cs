using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Models.Response;
using AmbientZero.Service.Models.Result;
using AmbientZero.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace AmbientZero.Tests.Integration.Scenarios;

public class OnboardingAndAuthFlowTests : IntegrationTestBase, IAsyncLifetime
{
    public OnboardingAndAuthFlowTests(CustomWebApplicationFactory factory) : base(factory) { }

    public async ValueTask InitializeAsync()
    {
        // Onboarding flips IsFirstRunSetup to "0". Restore to seed state so the
        // flow can run from scratch each test.
        using var context = Factory.CreateDbContext();

        var setup = await context.ApplicationSettings
            .SingleAsync(s => s.SettingName == "IsFirstRunSetup");
        setup.SettingValue = "1";

        var admin = await context.Users.SingleAsync(u => u.Username == "Admin");
        admin.Password = "";
        admin.IsActive = false;

        await context.SaveChangesAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Onboarding_FirstRun_SetupPending_ThenComplete_ThenLogin()
    {
        // 1. Fresh state: setup pending, tour pending (both seeded to "1")
        var status = await Client.GetFromJsonAsync<OnboardingValidationResult>("/Onboarding/ValidateOnboarding");
        Assert.True(status!.IsSetupPending);
        Assert.True(status.IsApplicationTourPending);

        // 2. Set language, unit, timezone
        (await Client.PatchAsync("/Onboarding/SetLanguage?language=en", null)).EnsureSuccessStatusCode();
        (await Client.PatchAsync("/Onboarding/SetUnit?unitId=1", null)).EnsureSuccessStatusCode();
        (await Client.PatchAsync("/Onboarding/SetTimeZone?timezone=UTC", null)).EnsureSuccessStatusCode();

        // 3. Set admin password — hashes and activates Admin
        (await Client.PatchAsync("/Onboarding/SetAdminPassword?password=Password123!", null))
            .EnsureSuccessStatusCode();

        // 4. Finish setup (IsFirstRunSetup = "0")
        (await Client.PatchAsync("/Onboarding/FinishOnboardingSetup", null)).EnsureSuccessStatusCode();

        // 5. Setup endpoint now Forbids (guard flipped)
        var afterSetup = await Client.PatchAsync("/Onboarding/SetLanguage?language=es", null);
        Assert.Equal(HttpStatusCode.Forbidden, afterSetup.StatusCode);

        // 6. Login now succeeds
        var login = await Client.PostAsJsonAsync("/Auth/Login", new LoginRequest
        {
            Username = "Admin",
            Password = "Password123!"
        });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<LoginResponse>())!.Token;
        Assert.False(string.IsNullOrEmpty(token));

        // 7. Tour still pending until FinishOnboardingTour
        var statusAfter = await Client.GetFromJsonAsync<OnboardingValidationResult>("/Onboarding/ValidateOnboarding");
        Assert.False(statusAfter!.IsSetupPending);
        Assert.True(statusAfter.IsApplicationTourPending);

        (await Client.PatchAsync("/Onboarding/FinishOnboardingTour", null)).EnsureSuccessStatusCode();

        var statusFinal = await Client.GetFromJsonAsync<OnboardingValidationResult>("/Onboarding/ValidateOnboarding");
        Assert.False(statusFinal!.IsSetupPending);
        Assert.False(statusFinal.IsApplicationTourPending);
    }

    [Fact]
    public async Task Login_AfterSetup_WithWrongPassword_Returns403()
    {
        await Builder.ActivateAdminAsync("Password123!");

        var login = await Client.PostAsJsonAsync("/Auth/Login", new LoginRequest
        {
            Username = "Admin",
            Password = "Wrong"
        });
        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);
    }
}