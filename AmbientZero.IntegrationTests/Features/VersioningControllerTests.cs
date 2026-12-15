using AmbientZero.Service.Models.Response;
using AmbientZero.Tests.Integration.Infrastructure;
using System.Net.Http.Json;
using Xunit;

namespace AmbientZero.Tests.Integration.Features.Versioning;

public class VersioningControllerTests : IntegrationTestBase
{
    public VersioningControllerTests(CustomWebApplicationFactory factory) : base(factory) { }

    [Fact]
    public async Task GetVersions_ReturnsFourSeededModules()
    {
        // Endpoint is unauthenticated per controller definition
        var versions = await Client.GetFromJsonAsync<List<VersioningResponse>>("/Versioning/GetVersions");

        Assert.NotNull(versions);
        Assert.Equal(4, versions!.Count);

        Assert.Contains(versions, v => v.Name == "API");
        Assert.Contains(versions, v => v.Name == "PCB");
        Assert.Contains(versions, v => v.Name == "Web");
        Assert.Contains(versions, v => v.Name == "Sensor Code");

        Assert.All(versions, v =>
        {
            Assert.Equal("0.0.0", v.LocalVersion);
            Assert.Null(v.RemoteVersion);
            Assert.Null(v.LastUpdated);
        });
    }
}