using SecurityLevel = AmbientZero.Service.Constants.Security;
using AmbientZero.Tests.Integration.Infrastructure;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace AmbientZero.Tests.Integration.Features.Security
{
    public class ProtectionPolicyTests : IntegrationTestBase, IAsyncLifetime
    {
        public ProtectionPolicyTests(CustomWebApplicationFactory factory) : base(factory) { }

        public ValueTask InitializeAsync() => ValueTask.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        private Task<HttpResponseMessage> CallProtectedEndpointAsync(string? protectionHeader = null)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/Sensor/GetSensorData");
            if (protectionHeader is not null)
            {
                request.Headers.Add("X-Protection-Mode", protectionHeader);
            }
            return Client.SendAsync(request);
        }

        [Fact]
        public async Task SecurityNone_NoHeader_NoJwt_Allowed()
        {
            await Builder.SetApplicationSecurityAsync(SecurityLevel.None);
            var response = await CallProtectedEndpointAsync();
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task SecuritySettings_NoHeader_NoJwt_Unauthorized()
        {
            await Builder.SetApplicationSecurityAsync(SecurityLevel.Settings);
            var response = await CallProtectedEndpointAsync();
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        // Security.Settings (1) < header 2 → bypass
        [Fact]
        public async Task SecuritySettings_HeaderMode2_NoJwt_Allowed()
        {
            await Builder.SetApplicationSecurityAsync(SecurityLevel.Settings);
            var response = await CallProtectedEndpointAsync(protectionHeader: "2");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        // Security.All (2) is not < 2 → no bypass; only JWT works
        [Fact]
        public async Task SecurityAll_HeaderMode2_NoJwt_StillUnauthorized()
        {
            await Builder.SetApplicationSecurityAsync(SecurityLevel.All);
            var response = await CallProtectedEndpointAsync(protectionHeader: "2");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task SecurityAll_WithJwt_Allowed()
        {
            await Builder.SetApplicationSecurityAsync(SecurityLevel.All);
            await AuthenticateAsAdminAsync();
            var response = await CallProtectedEndpointAsync();
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        // Authenticated path succeeds regardless of header
        [Fact]
        public async Task SecuritySettings_WithJwt_NoHeader_Allowed()
        {
            await Builder.SetApplicationSecurityAsync(SecurityLevel.Settings);
            await AuthenticateAsAdminAsync();
            var response = await CallProtectedEndpointAsync();
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}