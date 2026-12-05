using AmbientZero.Data.Constants;
using AmbientZero.Data.Entities;
using AmbientZero.Data.Interfaces;
using AmbientZero.Data.Transactions;
using AmbientZero.Service.Models.Request;
using AmbientZero.Service.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;

namespace AmbientZero.Service.Tests.Services;

public class ApplicationSettingsServiceTests
{
    private readonly IApplicationSettingRepository _applicationSettingRepository;
    private readonly ITransactionScope _transactionScope;
    private readonly ILogger<ApplicationSettingsService> _logger;

    private readonly ApplicationSettingsService _service;

    public ApplicationSettingsServiceTests()
    {
        _applicationSettingRepository = Substitute.For<IApplicationSettingRepository>();
        _transactionScope = Substitute.For<ITransactionScope>();
        _logger = Substitute.For<ILogger<ApplicationSettingsService>>();

        _service = new ApplicationSettingsService(
            _applicationSettingRepository,
            _transactionScope,
            _logger);
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenRepositoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ApplicationSettingsService(
                null!,
                _transactionScope,
                _logger));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenTransactionScopeIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ApplicationSettingsService(
                _applicationSettingRepository,
                null!,
                _logger));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenLoggerIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ApplicationSettingsService(
                _applicationSettingRepository,
                _transactionScope,
                null!));
    }

    [Fact]
    public void GetApplicationSettings_ShouldMapSettingsCorrectly()
    {
        _applicationSettingRepository
            .GetApplicationSettings()
            .Returns(new List<ApplicationSetting>()
            {
                new()
                {
                    SettingName = ApplicationSettingsConstants.TimeZone,
                    SettingValue = "Europe/Madrid"
                },
                new()
                {
                    SettingName = ApplicationSettingsConstants.DefaultUnit,
                    SettingValue = "1"
                }
            });

        var result = _service.GetApplicationSettings();

        Assert.NotNull(result);
        Assert.Equal("Europe/Madrid", result.TimeZone);
        Assert.Equal(1, result.DisplayUnit);
    }

    [Fact]
    public void GetApplicationSecurity_ShouldReturnNull_WhenSettingDoesNotExist()
    {
        _applicationSettingRepository
            .GetApplicationSettingByKey(ApplicationSettingsConstants.ApplicationSecurity)
            .Returns((ApplicationSetting?)null);

        var result = _service.GetApplicationSecurity();

        Assert.Null(result);
    }

    [Fact]
    public void SaveApplicationSettings_ShouldReturnFalse_WhenTransactionThrows()
    {
        _transactionScope
            .When(x => x.Execute(Arg.Any<Action>()))
            .Do(_ => throw new Exception("Boom"));

        var request = new ApplicationSettingsRequest()
        {
            TimeZone = "Europe/Madrid",
            DisplayUnit = 1
        };

        var result = _service.SaveApplicationSettings(request);

        Assert.False(result);
    }
}