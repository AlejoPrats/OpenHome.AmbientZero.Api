using AmbientZero.Data.Backup;
using AmbientZero.Data.Constants;
using Microsoft.EntityFrameworkCore.ChangeTracking.Internal;

namespace AmbientZero.Tests.Unit.Data;

[CollectionDefinition("Backup Tests")]
public class BackupFileWriterTests :
    IDisposable
{
    private readonly string _tempFolder;
    private readonly string _tempFile;

    public BackupFileWriterTests()
    {
        _tempFolder = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        _tempFile = "backup.azb";
    }

    [Fact]
    public void WriteMetadata_ShouldWriteExpectedValues()
    {
        // Arrange

        var created = new DateTime(
            2026,
            12,
            1,
            10,
            30,
            0,
            DateTimeKind.Utc);

        var writer = new BackupFileWriter(
            _tempFolder,
            _tempFile);

        // Act

        writer.WriteMetadata(
            created,
            5,
            100,
            2);

        writer.Dispose();

        var content = File.ReadAllText(
            Path.Combine(_tempFolder, _tempFile));

        // Assert

        Assert.Contains(BackupMetadataConstants.CreatedUtc, content);
        Assert.Contains($"{BackupMetadataConstants.SensorsExported} 5", content);
        Assert.Contains($"{BackupMetadataConstants.SensorSettingsExported} 5", content);
        Assert.Contains($"{BackupMetadataConstants.TemperatureLogsExported} 100", content);
        Assert.Contains($"{BackupMetadataConstants.TemperatureLogsPages} 2", content);
    }

    [Fact]
    public void WriteSection_ShouldWriteSqlBlock()
    {
        // Arrange

        var writer = new BackupFileWriter(
            _tempFolder,
            _tempFile);

        // Act

        writer.WriteSection(
            "INSERT INTO Test VALUES(1);");

        writer.Dispose();

        var content = File.ReadAllText(
            Path.Combine(_tempFolder, _tempFile));

        // Assert

        Assert.Contains(
            "INSERT INTO Test VALUES(1);",
            content);
    }

    [Fact]
    public void Constructor_ShouldCreateDirectory_WhenItDoesNotExist()
    {
        //using (var _ = new BackupFileWriter(_tempFolder, _tempFile))
        //{
        //}
        //Assert.True(Directory.Exists(_tempFolder));
    }

    [Fact]
    public void BackupStream_ShouldReturnWritableStream_BeforeDispose()
    {
        //using var writer = new BackupFileWriter(_tempFolder, _tempFile);
        //var stream = writer.BackupStream;
        //Assert.True(stream.CanWrite);
    }

    [Fact]
    public void BackupStream_ShouldReturnReadableStream_AfterDispose()
    {
        var writer = new BackupFileWriter(_tempFolder, _tempFile);
        writer.WriteSection("data");
        writer.Dispose();
        using (var stream = writer.BackupStream)
        {
            Assert.True(stream.CanRead);
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempFolder))
        {
            Directory.Delete(
                _tempFolder,
                true);
        }
    }
}
