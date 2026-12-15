using AmbientZero.Service.Interfaces;
using AmbientZero.Service.Models.Options;
using AmbientZero.Service.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using System.Text.Json;
using Xunit;

namespace AmbientZero.Tests.Unit.Services;

public class TemporalJsonServiceTests
{
    private readonly ILogger<TemporalJsonService<TestState>> _logger;
    private readonly TemporalJsonService<TestState> _service;
    private readonly string _tempFolder;
    private readonly string _filePath;

    public TemporalJsonServiceTests()
    {
        _tempFolder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempFolder);
        _filePath = Path.Combine(_tempFolder, "status.json");
        _logger = Substitute.For<ILogger<TemporalJsonService<TestState>>>();
        _service = new TemporalJsonService<TestState>(
            _logger,
            Options.Create(new DefinedPath { RamDisk = _tempFolder }));
    }

    [Fact]
    public void Constructor_ShouldCreateInstance()
    {
        Assert.NotNull(_service);
    }

    [Fact]
    public async Task SaveBackground_ShouldPersistSerializedState()
    {
        var state = new TestState
        {
            Name = "Victor",
            Value = 42
        };

        _service.UpdateState(state);

        _service.SaveBackground();

        await Task.Delay(250);

        Assert.True(File.Exists(_filePath));

        string content = await File.ReadAllTextAsync(_filePath);

        Assert.Contains("Victor", content);
        Assert.Contains("42", content);
    }

    [Fact]
    public void SaveBackground_ShouldNotThrow_WhenSnapshotHasNotBeenInitialized()
    {
        var exception = Record.Exception(() =>
        {
            _service.SaveBackground();
        });

        Assert.Null(exception);
    }

    [Fact]
    public async Task SaveBackground_ShouldPersistLatestSnapshot()
    {
        _service.UpdateState(new TestState
        {
            Name = "First",
            Value = 1
        });

        _service.UpdateState(new TestState
        {
            Name = "Second",
            Value = 2
        });

        _service.SaveBackground();

        await Task.Delay(250);

        string content = await File.ReadAllTextAsync(_filePath);

        Assert.Contains("Second", content);
        Assert.DoesNotContain("First", content);
    }

    [Fact]
    public async Task SaveBackground_ShouldHandleMultipleConcurrentCalls()
    {
        _service.UpdateState(new TestState
        {
            Name = "Concurrent",
            Value = 99
        });

        Parallel.For(0, 25, _ =>
        {
            _service.SaveBackground();
        });

        await Task.Delay(500);

        Assert.True(File.Exists(_filePath));

        string content = await File.ReadAllTextAsync(_filePath);

        Assert.Contains("Concurrent", content);
    }

    [Fact]
    public async Task UpdateState_ShouldSerializeValidJson()
    {
        _service.UpdateState(new TestState
        {
            Name = "JsonValidation",
            Value = 123
        });

        _service.SaveBackground();

        await Task.Delay(250);

        string content = await File.ReadAllTextAsync(_filePath);

        var deserialized =
            JsonSerializer.Deserialize<TestState>(content);

        Assert.NotNull(deserialized);
        Assert.Equal("JsonValidation", deserialized.Name);
        Assert.Equal(123, deserialized.Value);
    }

    public class TestState
    {
        public string Name { get; set; } = string.Empty;

        public int Value { get; set; }
    }
}