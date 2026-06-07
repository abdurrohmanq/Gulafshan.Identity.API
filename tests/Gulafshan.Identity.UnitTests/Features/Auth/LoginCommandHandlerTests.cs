using Bogus;
using FluentAssertions;
using Gulafshan.Client;
using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Application.Features.Auth.Commands.Login;
using Gulafshan.Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using NSubstitute;

namespace Gulafshan.Identity.UnitTests.Features.Auth;

public class LoginCommandHandlerTests
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IGulafshanClient _gulafshanClient;
    private readonly LoginCommandHandler _handler;
    private readonly Faker _faker = new();

    public LoginCommandHandlerTests()
    {
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(),
            null, null, null, null, null, null, null, null);

        _jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
        _dateTimeProvider = Substitute.For<IDateTimeProvider>();
        _gulafshanClient = Substitute.For<IGulafshanClient>();

        _dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);

        _handler = new LoginCommandHandler(
            _userManager,
            _jwtTokenGenerator,
            _dateTimeProvider,
            _gulafshanClient);
    }

    [Fact]
    public async Task Handle_ValidCredentials_ReturnsSuccess()
    {
        // Arrange
        var email = _faker.Internet.Email();
        var password = "Password123";
        var user = ApplicationUser.Create(email, _faker.Name.FullName());
        var customerId = Guid.NewGuid();

        _userManager.FindByEmailAsync(email).Returns(user);
        _userManager.CheckPasswordAsync(user, password).Returns(true);
        _userManager.GetRolesAsync(user).Returns(["Customer"]);
        _userManager.UpdateAsync(user).Returns(IdentityResult.Success);
        _gulafshanClient.GetCustomerId(user.Id).Returns(customerId);
        _jwtTokenGenerator
            .GenerateAccessToken(user, Arg.Any<IList<string>>(), customerId, null, null)
            .Returns("access-token");
        _jwtTokenGenerator.GenerateRefreshToken().Returns("refresh-token");

        var command = new LoginCommand(email, password);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().Be("access-token");
        result.Value.RefreshToken.Should().Be("refresh-token");
    }

    [Fact]
    public async Task Handle_UserNotFound_ReturnsFailureWithInvalidCredentials()
    {
        // Arrange
        _userManager.FindByEmailAsync(Arg.Any<string>()).Returns((ApplicationUser?)null);
        var command = new LoginCommand(_faker.Internet.Email(), "Password123");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("InvalidCredentials");
    }

    [Fact]
    public async Task Handle_WrongPassword_ReturnsFailureWithInvalidCredentials()
    {
        // Arrange
        var user = ApplicationUser.Create(_faker.Internet.Email(), _faker.Name.FullName());
        _userManager.FindByEmailAsync(Arg.Any<string>()).Returns(user);
        _userManager.CheckPasswordAsync(user, Arg.Any<string>()).Returns(false);

        var command = new LoginCommand(_faker.Internet.Email(), "WrongPassword1");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("InvalidCredentials");
    }

    [Fact]
    public async Task Handle_DeactivatedAccount_ReturnsFailureWithAccountDeactivated()
    {
        // Arrange
        var user = ApplicationUser.Create(_faker.Internet.Email(), _faker.Name.FullName());
        user.Deactivate();
        _userManager.FindByEmailAsync(Arg.Any<string>()).Returns(user);

        var command = new LoginCommand(_faker.Internet.Email(), "Password123");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("AccountDeactivated");
    }
}
