using System.Net.Http.Headers;
using System.Net.Http.Json;
using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Models.Result;
using Xunit;

namespace AmbientZero.Tests.Integration.Infrastructure;

public abstract class IntegrationTestBase : IClassFixture<CustomWebApplicationFactory>
{
    protected readonly CustomWebApplicationFactory Factory;
    protected readonly HttpClient Client;
    protected readonly TestDataBuilder Builder;

    protected IntegrationTestBase(CustomWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
        Builder = new TestDataBuilder(factory);
    }

    /// <summary>
    /// Activates Admin (if not already activated for this factory instance) and
    /// attaches a Bearer token to <see cref="Client"/>. Calls /Auth/Login at
    /// most once per factory instance to stay under the "LoginLimit" rate
    /// limiter (5 per 5 min, one shared "unknown" bucket per factory since
    /// TestServer has no RemoteIpAddress).
    /// </summary>
    protected async Task AuthenticateAsAdminAsync()
    {
        if (Factory.CachedAdminToken is null)
        {
            await Builder.ActivateAdminAsync();

            var login = await Client.PostAsJsonAsync("/Auth/Login", new LoginRequest
            {
                Username = "Admin",
                Password = "Password123!"
            });
            login.EnsureSuccessStatusCode();

            var result = await login.Content.ReadFromJsonAsync<LoginResponse>();
            Assert.NotNull(result);
            Factory.CachedAdminToken = result!.Token;
        }

        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", Factory.CachedAdminToken);
    }
}