using AmbientZero.Data.Constants;
using AmbientZero.Data.Entities;
using AmbientZero.Data.Interfaces;
using AmbientZero.Data.Transactions;
using AmbientZero.Service.Constants;
using AmbientZero.Service.Interfaces;
using AmbientZero.Service.Models;
using AmbientZero.Service.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace AmbientZero.Service.Tests.Services;

public class BackupServiceTests
{
    protected readonly IBackupRepository _backupRepository;
    protected readonly IApplicationSettingRepository _applicationSettingRepository;
    protected readonly IBashScriptsService _bashScriptsService;
    protected readonly ITransactionScope _transactionScope;
    protected readonly ITemporalJsonService<ProcessProgress> _temporalJsonService;
    protected readonly ILogger<BackupService> _logger;

    protected readonly BackupService _sut;

    public BackupServiceTests()
    {
        _backupRepository =
            Substitute.For<IBackupRepository>();

        _applicationSettingRepository =
            Substitute.For<IApplicationSettingRepository>();

        _bashScriptsService =
            Substitute.For<IBashScriptsService>();

        _transactionScope =
            Substitute.For<ITransactionScope>();

        _temporalJsonService =
            Substitute.For<ITemporalJsonService<ProcessProgress>>();

        _logger =
            Substitute.For<ILogger<BackupService>>();

        _sut = new BackupService(
            _backupRepository,
            _applicationSettingRepository,
            _bashScriptsService,
            _transactionScope,
            _temporalJsonService,
            _logger);
    }

    [Fact]
    public void GenerateBackup_ShouldInitializeProgressAndExecuteExport()
    {
        // Act

        _sut.GenerateBackup();

        // Assert

        _temporalJsonService
            .Received(1)
            .UpdateState(
                Arg.Is<ProcessProgress>(
                    x => x.Percentage == 0 &&
                         x.Status == "Starting"));

        _temporalJsonService
            .Received(1)
            .SaveBackground();

        _bashScriptsService
            .Received(1)
            .OfflineExecution(
                ExecutionModeConstants.Export);
    }

    [Fact]
    public void ImportBackup_ShouldInitializeProgressAndExecuteImport()
    {
        // Act

        _sut.ImportBackup();

        // Assert

        _temporalJsonService
            .Received(1)
            .UpdateState(
                Arg.Is<ProcessProgress>(
                    x => x.Percentage == 0 &&
                         x.Status == "Starting"));

        _temporalJsonService
            .Received(1)
            .SaveBackground();

        _bashScriptsService
            .Received(1)
            .OfflineExecution(
                ExecutionModeConstants.Import);
    }

    [Fact]
    public void GenerateBackupFile_ShouldReturnFalse_WhenNoDevicesFound()
    {
        // Arrange

        _backupRepository
            .GetDevicesInformation()
            .Returns((IEnumerable<DeviceInformation>?)null);

        // Act

        var result = _sut.GenerateBackupFile();

        // Assert

        Assert.False(result);
    }

    [Fact]
    public void GenerateBackupFile_ShouldUpdateLastBackupDate_WhenSuccessful()
    {

        // Act

        bool result = _sut.GenerateBackupFile();

        // Assert

        Assert.True(result);

        _applicationSettingRepository
            .Received(1)
            .UpdateApplicationSetting(
                ApplicationSettingsConstants.LastBackupDate,
                Arg.Any<string>());
    }

    [Fact]
    public async Task BackupFileUpload_ShouldReturnFalse_WhenCopyFails()
    {
        // Arrange

        var file = Substitute.For<IFormFile>();

        file
            .CopyToAsync(
                Arg.Any<Stream>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException(
                new IOException()));

        // Act

        var result = await _sut.BackupFileUpload(file);

        // Assert

        Assert.False(result);
    }

    [Fact]
    public void ImportBackupFile_ShouldReturnFailure_WhenSqlExecutionFails()
    {
        CreateImportFile();

        _backupRepository
            .When(x => x.ExecuteSqlRaw(Arg.Any<string>()))
            .Do(_ => throw new Exception("SQL execution failed"));

        _transactionScope
            .When(x => x.Execute(Arg.Any<Action>()))
            .Do(callInfo => callInfo.Arg<Action>()());

        var result = _sut.ImportBackupFile();

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.ErrorMessage);
    }

    private void CreateImportFile()
    {
        string uploadBackupPath = Path.Combine(AppContext.BaseDirectory, "Data", "Import");
        string backupFileName = "AmbientZero_Import.sql"; 

        Directory.CreateDirectory(uploadBackupPath);
       
        File.WriteAllText(Path.Combine(uploadBackupPath,backupFileName),
            $"""
        {BackupMetadataConstants.CreatedUtc} 2026-01-01T00:00:00.0000000Z
        {BackupMetadataConstants.SensorsExported} 1
        {BackupMetadataConstants.SensorSettingsExported} 1
        {BackupMetadataConstants.TemperatureLogsExported} 1
        {BackupMetadataConstants.TemperatureLogsPages} 3

        -- SECTION: SENSOR SETTINGS START
        INSERT INTO sensorSetting () VALUES
        (''),
        ('','','');
        -- SECTION: SENSOR SETTINGS END
        """);
    }
}

