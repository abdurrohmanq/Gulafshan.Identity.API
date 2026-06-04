using FluentAssertions;
using Gulafshan.Identity.Application.Features.Auth.Commands.Login;
using Gulafshan.Identity.Application.Features.Auth.Commands.Register;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;

namespace Gulafshan.Identity.IntegrationTests.Auth;

public class AuthEndpointsIntegrationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Register_ValidRequest_Returns201()
    {
        // Arrange
        var command = new RegisterCommand(
            "Test User",
            $"test_{Guid.NewGuid()}@example.com",
            "Password123",
            "Password123");

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Register_InvalidEmail_Returns400()
    {
        // Arrange
        var command = new RegisterCommand("Test User", "not-an-email", "Password123", "Password123");

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_NonExistentUser_Returns401()
    {
        // Arrange
        var command = new LoginCommand("nonexistent@example.com", "Password123");

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
