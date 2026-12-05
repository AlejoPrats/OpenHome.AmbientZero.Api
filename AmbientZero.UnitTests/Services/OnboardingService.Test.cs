using AmbientZero.Data.Constants;
using AmbientZero.Data.Entities;
using AmbientZero.Data.Interfaces;
using AmbientZero.Data.Transactions;
using AmbientZero.Service.Interfaces;
using AmbientZero.Service.Services;
using NSubstitute;
using Xunit;

namespace AmbientZero.Service.Tests.Services;

public class OnboardingServiceTests
{
    private readonly IApplicationSettingRepository _applicationSettingRepository;
    private readonly ISecurityService _securityService;
    private readonly IUserRepository _userRepository;
    private readonly ITransactionScope _transactionScope;

    private readonly OnboardingService _service;

    public OnboardingServiceTests()
    {
        _applicationSettingRepository = Substitute.For<IApplicationSettingRepository>();
        _securityService = Substitute.For<ISecurityService>();
        _userRepository = Substitute.For<IUserRepository>();
        _transactionScope = Substitute.For<ITransactionScope>();

        _service = new OnboardingService(
            _applicationSettingRepository,
            _securityService,
            _userRepository,
            _transactionScope);
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenApplicationSettingRepositoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new OnboardingService(
                null!,
                _securityService,
                _userRepository,
                _transactionScope));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenSecurityServiceIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new OnboardingService(
                _applicationSettingRepository,
                null!,
                _userRepository,
                _transactionScope));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenUserRepositoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new OnboardingService(
                _applicationSettingRepository,
                _securityService,
                null!,
                _transactionScope));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenTransactionScopeIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new OnboardingService(
                _applicationSettingRepository,
                _securityService,
                _userRepository,
                null!));
    }

    [Fact]
    public void ValidateOnboardingStatus_ShouldReturnExpectedValues()
    {
        _applicationSettingRepository
            .GetApplicationSettingByKey(ApplicationSettingsConstants.IsFirstRunSetup)
            .Returns(new ApplicationSetting
            {
                SettingValue = "1"
            });

        _applicationSettingRepository
            .GetApplicationSettingByKey(ApplicationSettingsConstants.IsFirstRun)
            .Returns(new ApplicationSetting
            {
                SettingValue = "0"
            });

        var result = _service.ValidateOnboardingStatus();

        Assert.True(result.IsSetupPending);
        Assert.False(result.IsApplicationTourPending);
    }

    [Fact]
    public void ValidateOnboardingSetup_ShouldReturnTrue_WhenSetupPending()
    {
        _applicationSettingRepository
            .GetApplicationSettingByKey(ApplicationSettingsConstants.IsFirstRunSetup)
            .Returns(new ApplicationSetting
            {
                SettingValue = "1"
            });

        var result = _service.ValidateOnboardingSetup();

        Assert.True(result);
    }

    [Fact]
    public void ValidateOnboardingSetup_ShouldReturnFalse_WhenSetupCompleted()
    {
        _applicationSettingRepository
            .GetApplicationSettingByKey(ApplicationSettingsConstants.IsFirstRunSetup)
            .Returns(new ApplicationSetting
            {
                SettingValue = "0"
            });

        var result = _service.ValidateOnboardingSetup();

        Assert.False(result);
    }

    [Fact]
    public void SaveLanguage_ShouldUpdateSetting()
    {
        _service.SaveLanguage("en");

        _applicationSettingRepository
            .Received(1)
            .UpdateApplicationSetting(
                ApplicationSettingsConstants.DefaultLanguage,
                "en");
    }

    [Fact]
    public void SaveUnit_ShouldUpdateSetting()
    {
        _service.SaveUnit("1");

        _applicationSettingRepository
            .Received(1)
            .UpdateApplicationSetting(
                ApplicationSettingsConstants.DefaultUnit,
                "1");
    }

    [Fact]
    public void SaveTimeZone_ShouldUpdateSetting()
    {
        _service.SaveTimeZone("Europe/Madrid");

        _applicationSettingRepository
            .Received(1)
            .UpdateApplicationSetting(
                ApplicationSettingsConstants.TimeZone,
                "Europe/Madrid");
    }

    [Fact]
    public void SaveAdminPassword_ShouldReturnFalse_WhenHashingFails()
    {
        _securityService
            .HashPassword(
                ApplicationSettingsConstants.AdminUsername,
                "password")
            .Returns((string?)null);

        var result = _service.SaveAdminPassword("password");

        Assert.False(result);
    }

    [Fact]
    public void SaveAdminPassword_ShouldReturnTrue_WhenPasswordSaved()
    {
        _securityService
            .HashPassword(
                ApplicationSettingsConstants.AdminUsername,
                "password")
            .Returns("hash");

        _transactionScope
            .When(x => x.Execute(Arg.Any<Action>()))
            .Do(x => x.Arg<Action>().Invoke());

        var result = _service.SaveAdminPassword("password");

        Assert.True(result);

        _userRepository
            .Received(1)
            .UpdatePassword(
                ApplicationSettingsConstants.AdminUsername,
                "hash");

        _userRepository
            .Received(1)
            .ActivateUser(
                ApplicationSettingsConstants.AdminUsername);
    }

    [Fact]
    public void SaveAdminPassword_ShouldReturnFalse_WhenTransactionFails()
    {
        _securityService
            .HashPassword(
                ApplicationSettingsConstants.AdminUsername,
                "password")
            .Returns("hash");

        _transactionScope
            .When(x => x.Execute(Arg.Any<Action>()))
            .Do(_ => throw new Exception());

        var result = _service.SaveAdminPassword("password");

        Assert.False(result);
    }

    [Fact]
    public void FinishOnboardingSetup_ShouldReturnTrue_WhenRepositoryReturnsOne()
    {
        _applicationSettingRepository
            .UpdateApplicationSetting(
                ApplicationSettingsConstants.IsFirstRunSetup,
                "0")
            .Returns(1);

        var result = _service.FinishOnboardingSetup();

        Assert.True(result);
    }

    [Fact]
    public void FinishOnboardingSetup_ShouldReturnFalse_WhenRepositoryReturnsZero()
    {
        _applicationSettingRepository
            .UpdateApplicationSetting(
                ApplicationSettingsConstants.IsFirstRunSetup,
                "0")
            .Returns(0);

        var result = _service.FinishOnboardingSetup();

        Assert.False(result);
    }

    [Fact]
    public void FinishOnboardingTour_ShouldReturnTrue_WhenRepositoryReturnsOne()
    {
        _applicationSettingRepository
            .UpdateApplicationSetting(
                ApplicationSettingsConstants.IsFirstRun,
                "0")
            .Returns(1);

        var result = _service.FinishOnboardingTour();

        Assert.True(result);
    }

    [Fact]
    public void FinishOnboardingTour_ShouldReturnFalse_WhenRepositoryReturnsZero()
    {
        _applicationSettingRepository
            .UpdateApplicationSetting(
                ApplicationSettingsConstants.IsFirstRun,
                "0")
            .Returns(0);

        var result = _service.FinishOnboardingTour();

        Assert.False(result);
    }
}