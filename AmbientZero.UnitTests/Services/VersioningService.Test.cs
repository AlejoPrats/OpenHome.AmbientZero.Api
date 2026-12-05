using AmbientZero.Data.Constants;
using AmbientZero.Data.Entities;
using AmbientZero.Data.Interfaces;
using AmbientZero.Data.Transactions;
using AmbientZero.Service.Constants;
using AmbientZero.Service.Interfaces;
using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;

namespace AmbientZero.Service.Tests.Services;

public class VersioningServiceTests
{
    private readonly IApplicationSettingRepository _applicationSettingRepository;
    private readonly IApplicationVersionRepository _applicationVersionRepository;
    private readonly ITransactionScope _transactionScope;
    private readonly IBashScriptsService _bashScriptsService;
    private readonly ILogger<VersioningService> _logger;

    private readonly VersioningService _service;

    public VersioningServiceTests()
    {
        _applicationSettingRepository = Substitute.For<IApplicationSettingRepository>();
        _applicationVersionRepository = Substitute.For<IApplicationVersionRepository>();
        _transactionScope = Substitute.For<ITransactionScope>();
        _bashScriptsService = Substitute.For<IBashScriptsService>();
        _logger = Substitute.For<ILogger<VersioningService>>();

        _service = new VersioningService(
            _applicationSettingRepository,
            _applicationVersionRepository,
            _transactionScope,
            _bashScriptsService,
            _logger);
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenApplicationSettingRepositoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new VersioningService(
                null!,
                _applicationVersionRepository,
                _transactionScope,
                _bashScriptsService,
                _logger));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenApplicationVersionRepositoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new VersioningService(
                _applicationSettingRepository,
                null!,
                _transactionScope,
                _bashScriptsService,
                _logger));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenTransactionScopeIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new VersioningService(
                _applicationSettingRepository,
                _applicationVersionRepository,
                null!,
                _bashScriptsService,
                _logger));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenBashScriptsServiceIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new VersioningService(
                _applicationSettingRepository,
                _applicationVersionRepository,
                _transactionScope,
                null!,
                _logger));
    }

    [Fact]
    public void GetVersions_ShouldReturnNull_WhenNoVersionsExist()
    {
        _applicationVersionRepository
            .GetApplicationVersions()
            .Returns(new List<ApplicationVersion>());

        var result = _service.GetVersions();

        Assert.Null(result);
    }

    [Fact]
    public void GetVersions_ShouldMapVersions()
    {
        var date = DateTime.UtcNow;

        _applicationVersionRepository
            .GetApplicationVersions()
            .Returns(new List<ApplicationVersion>
            {
                new()
                {
                    ModuleId = Guid.NewGuid().ToString(),
                    ModuleName = "API",
                    LocalVersion = "1.0.0",
                    RemoteVersion = "1.1.0",
                    LastUpdatedOn = date
                }
            });

        var result = _service.GetVersions();

        Assert.NotNull(result);

        var version = Assert.Single(result);

        Assert.Equal("API", version.Name);
        Assert.Equal("1.0.0", version.LocalVersion);
        Assert.Equal("1.1.0", version.RemoteVersion);
        Assert.Equal(date, version.LastUpdated);
    }

    [Fact]
    public async Task UpdateModule_ShouldInvokeApiScript()
    {
        await _service.UpdateModule(new UpdateModuleRequest
        {
            ModuleId = Guid.Parse(ApplicationVersionConstants.APIModuleId),
            HasFile = true
        });

        await _bashScriptsService
            .Received(1)
            .UpdateModule(
                ApplicationVersionConstants.APIScript,
                "http://192.168.50.170/appRepo/ambientzeroapi.zip",
                ApplicationVersionConstants.APIModuleId,
                true);
    }

    [Fact]
    public async Task UpdateModule_ShouldInvokeWebScript()
    {
        await _service.UpdateModule(new UpdateModuleRequest
        {
            ModuleId = Guid.Parse(ApplicationVersionConstants.WebModuleId),
            HasFile = true
        });

        await _bashScriptsService
            .Received(1)
            .UpdateModule(
                ApplicationVersionConstants.WebScript,
                "http://192.168.50.170/appRepo/ambientzeroweb.zip",
                ApplicationVersionConstants.WebModuleId,
                true);
    }

    [Fact]
    public async Task UploadModuleFile_ShouldReturnFalse_WhenExtensionIsNotZip()
    {
        var file = Substitute.For<IFormFile>();

        file.FileName.Returns("test.txt");

        var result = await _service.UploadModuleFile(
            file,
            ApplicationVersionConstants.APIModuleId);

        Assert.False(result);
    }

    [Fact]
    public async Task UploadModuleFile_ShouldReturnFalse_WhenModuleIdIsUnknown()
    {
        var file = Substitute.For<IFormFile>();

        file.FileName.Returns("test.zip");

        var result = await _service.UploadModuleFile(
            file,
            Guid.NewGuid().ToString());

        Assert.False(result);
    }

    [Fact]
    public async Task UploadModuleFile_ShouldReturnTrue_ForApiModule()
    {
        var file = Substitute.For<IFormFile>();

        file.FileName.Returns("update.zip");

        file.CopyToAsync(Arg.Any<Stream>())
            .Returns(Task.CompletedTask);

        var result = await _service.UploadModuleFile(
            file,
            ApplicationVersionConstants.APIModuleId);

        Assert.True(result);

        await file.Received(1)
            .CopyToAsync(Arg.Any<Stream>());
    }

    [Fact]
    public async Task UploadModuleFile_ShouldReturnTrue_ForWebModule()
    {
        var file = Substitute.For<IFormFile>();

        file.FileName.Returns("update.zip");

        file.CopyToAsync(Arg.Any<Stream>())
            .Returns(Task.CompletedTask);

        var result = await _service.UploadModuleFile(
            file,
            ApplicationVersionConstants.WebModuleId);

        Assert.True(result);

        await file.Received(1)
            .CopyToAsync(Arg.Any<Stream>());
    }
}