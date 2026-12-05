using AmbientZero.Data.Entities;
using AmbientZero.Data.Interfaces;
using AmbientZero.Service.Models.Options;
using AmbientZero.Service.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using NSubstitute;
using System.IdentityModel.Tokens.Jwt;
using Xunit;

namespace AmbientZero.Service.Tests.Services;

public class AuthServiceTests
{
    private readonly IUserRepository _userRepository;
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _userRepository = Substitute.For<IUserRepository>();

        var secrets = Options.Create(new Secrets
        {
            TokenEncryptionKey = "ThisIsATestKeyWithEnoughLength123456"
        });

        _service = new AuthService(
            secrets,
            _userRepository);
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenUserRepositoryIsNull()
    {
        var secrets = Options.Create(new Secrets
        {
            TokenEncryptionKey = "ThisIsATestKeyWithEnoughLength123456"
        });

        Assert.Throws<ArgumentNullException>(() =>
            new AuthService(
                secrets,
                null!));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenSecretsValueIsNull()
    {
        var options = Substitute.For<IOptions<Secrets>>();
        options.Value.Returns((Secrets)null!);

        Assert.Throws<ArgumentNullException>(() =>
            new AuthService(
                options,
                _userRepository));
    }

    [Fact]
    public void AuthUser_ShouldReturnNull_WhenUserDoesNotExist()
    {
        _userRepository
            .GetUserByUsername("victor")
            .Returns((User?)null);

        var result = _service.AuthUser(
            "victor",
            "password");

        Assert.Null(result);
    }

    [Fact]
    public void AuthUser_ShouldReturnNull_WhenPasswordIsIncorrect()
    {
        var passwordHasher = new PasswordHasher<string>();

        var user = new User
        {
            Id = 1,
            Username = "victor",
            Password = passwordHasher.HashPassword(
                "victor",
                "correct-password")
        };

        _userRepository
            .GetUserByUsername("victor")
            .Returns(user);

        var result = _service.AuthUser(
            "victor",
            "wrong-password");

        Assert.Null(result);
    }

    [Fact]
    public void AuthUser_ShouldReturnJwt_WhenPasswordIsCorrect()
    {
        var passwordHasher = new PasswordHasher<string>();

        var user = new User
        {
            Id = 1,
            Username = "victor",
            Password = passwordHasher.HashPassword(
                "victor",
                "password")
        };

        _userRepository
            .GetUserByUsername("victor")
            .Returns(user);

        var result = _service.AuthUser(
            "victor",
            "password");

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public void AuthUser_ShouldContainExpectedClaims_WhenAuthenticationSucceeds()
    {
        var passwordHasher = new PasswordHasher<string>();

        var user = new User
        {
            Id = 42,
            Username = "victor",
            Password = passwordHasher.HashPassword(
                "victor",
                "password")
        };

        _userRepository
            .GetUserByUsername("victor")
            .Returns(user);

        var token = _service.AuthUser(
            "victor",
            "password");

        Assert.NotNull(token);

        var jwt = new JwtSecurityTokenHandler()
            .ReadJwtToken(token);

        Assert.Equal(
            "42",
            jwt.Claims.First(x => x.Type == "userId").Value);

        Assert.Equal(
            "victor",
            jwt.Claims.First(x => x.Type == "userName").Value);
    }
}