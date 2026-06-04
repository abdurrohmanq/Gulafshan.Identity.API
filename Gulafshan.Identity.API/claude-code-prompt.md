# Claude Code — Gulafshon.Identity Full Build Prompt

## Context

I have a .NET 10 solution with one project already created: `Gulafshon.Identity.API`.
Working directory contains this project. Build a **production-grade Identity microservice** from scratch using Vertical Slice Architecture + Clean Architecture hybrid.

Read `CLAUDE.md` in this directory first. Every rule there is non-negotiable throughout the entire build.

---

## Tech Stack (exact versions)

| Package | Purpose |
|---|---|
| .NET 10 | Runtime |
| ASP.NET Core Identity | User management, password hashing |
| Entity Framework Core 10 | ORM (PostgreSQL via Npgsql) |
| MediatR 12 | CQRS dispatch |
| FluentValidation 11 | Input validation |
| FluentResults or custom Result pattern | Railway-oriented error handling |
| Microsoft.AspNetCore.Authentication.JwtBearer | JWT auth |
| Scrutor | Assembly scanning for DI |
| Serilog | Structured logging (console + file sinks) |
| Mapster | Object mapping (faster than AutoMapper) |
| StackExchange.Redis | Refresh token blacklisting + rate limit state |
| Bogus (test only) | Fake data generation |
| xUnit + FluentAssertions + NSubstitute | Unit tests |
| Testcontainers.PostgreSql | Integration tests |
| NetArchTest.Rules | Architecture boundary tests |

---

## Step 1 — Solution Structure

Create the following projects. `Gulafshon.Identity.API` already exists.

```
Gulafshon.Identity/
├── src/
│   ├── Gulafshon.Identity.API/          ← already exists
│   ├── Gulafshon.Identity.Application/
│   ├── Gulafshon.Identity.Domain/
│   └── Gulafshon.Identity.Infrastructure/
└── tests/
    ├── Gulafshon.Identity.UnitTests/
    ├── Gulafshon.Identity.IntegrationTests/
    └── Gulafshon.Identity.ArchitectureTests/
```

Run these commands to create the projects and wire up references:

```bash
# From solution root
dotnet new classlib -n Gulafshon.Identity.Domain -o src/Gulafshon.Identity.Domain --framework net10.0
dotnet new classlib -n Gulafshon.Identity.Application -o src/Gulafshon.Identity.Application --framework net10.0
dotnet new classlib -n Gulafshon.Identity.Infrastructure -o src/Gulafshon.Identity.Infrastructure --framework net10.0
dotnet new xunit -n Gulafshon.Identity.UnitTests -o tests/Gulafshon.Identity.UnitTests --framework net10.0
dotnet new xunit -n Gulafshon.Identity.IntegrationTests -o tests/Gulafshon.Identity.IntegrationTests --framework net10.0
dotnet new xunit -n Gulafshon.Identity.ArchitectureTests -o tests/Gulafshon.Identity.ArchitectureTests --framework net10.0

# Add to solution
dotnet sln add src/Gulafshon.Identity.Domain/
dotnet sln add src/Gulafshon.Identity.Application/
dotnet sln add src/Gulafshon.Identity.Infrastructure/
dotnet sln add tests/Gulafshon.Identity.UnitTests/
dotnet sln add tests/Gulafshon.Identity.IntegrationTests/
dotnet sln add tests/Gulafshon.Identity.ArchitectureTests/

# Project references (STRICT dependency direction)
dotnet add src/Gulafshon.Identity.Application/ reference src/Gulafshon.Identity.Domain/
dotnet add src/Gulafshon.Identity.Infrastructure/ reference src/Gulafshon.Identity.Application/
dotnet add src/Gulafshon.Identity.Infrastructure/ reference src/Gulafshon.Identity.Domain/
dotnet add src/Gulafshon.Identity.API/ reference src/Gulafshon.Identity.Application/
dotnet add src/Gulafshon.Identity.API/ reference src/Gulafshon.Identity.Infrastructure/
dotnet add tests/Gulafshon.Identity.UnitTests/ reference src/Gulafshon.Identity.Application/
dotnet add tests/Gulafshon.Identity.UnitTests/ reference src/Gulafshon.Identity.Domain/
dotnet add tests/Gulafshon.Identity.IntegrationTests/ reference src/Gulafshon.Identity.Infrastructure/
dotnet add tests/Gulafshon.Identity.IntegrationTests/ reference src/Gulafshon.Identity.Application/
dotnet add tests/Gulafshon.Identity.ArchitectureTests/ reference src/Gulafshon.Identity.Domain/
dotnet add tests/Gulafshon.Identity.ArchitectureTests/ reference src/Gulafshon.Identity.Application/
dotnet add tests/Gulafshon.Identity.ArchitectureTests/ reference src/Gulafshon.Identity.Infrastructure/
dotnet add tests/Gulafshon.Identity.ArchitectureTests/ reference src/Gulafshon.Identity.API/
```

---

## Step 2 — NuGet Packages

Install exactly these packages per project:

**Domain** (zero external dependencies — only .NET BCL):
```bash
cd src/Gulafshon.Identity.Domain
# No NuGet packages. Pure C#.
```

**Application**:
```bash
cd src/Gulafshon.Identity.Application
dotnet add package MediatR --version 12.*
dotnet add package FluentValidation --version 11.*
dotnet add package Microsoft.Extensions.DependencyInjection.Abstractions
dotnet add package Microsoft.AspNetCore.Identity.Core
dotnet add package Mapster --version 7.*
dotnet add package Mapster.DependencyInjection
```

**Infrastructure**:
```bash
cd src/Gulafshon.Identity.Infrastructure
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
dotnet add package StackExchange.Redis
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.Console
dotnet add package Serilog.Sinks.File
dotnet add package Scrutor
dotnet add package Microsoft.Extensions.Configuration.Abstractions
```

**API**:
```bash
cd src/Gulafshon.Identity.API
dotnet add package Serilog.AspNetCore
dotnet add package Microsoft.AspNetCore.OpenApi
dotnet add package Asp.Versioning.Http
dotnet add package Asp.Versioning.Mvc.ApiExplorer
dotnet add package Microsoft.AspNetCore.RateLimiting
```

**UnitTests**:
```bash
cd tests/Gulafshon.Identity.UnitTests
dotnet add package FluentAssertions
dotnet add package NSubstitute
dotnet add package Bogus
```

**IntegrationTests**:
```bash
cd tests/Gulafshon.Identity.IntegrationTests
dotnet add package Testcontainers.PostgreSql
dotnet add package FluentAssertions
dotnet add package Microsoft.AspNetCore.Mvc.Testing
```

**ArchitectureTests**:
```bash
cd tests/Gulafshon.Identity.ArchitectureTests
dotnet add package NetArchTest.Rules
dotnet add package FluentAssertions
```

---

## Step 3 — Domain Layer

Create these files in `src/Gulafshon.Identity.Domain/`:

### Primitives

**`Primitives/Entity.cs`**
```csharp
namespace Gulafshon.Identity.Domain.Primitives;

public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected Entity(TId id) => Id = id;

    protected Entity() { } // EF Core

    public TId Id { get; protected set; } = default!;

    public IReadOnlyList<IDomainEvent> GetDomainEvents() =>
        _domainEvents.AsReadOnly();

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void RaiseDomainEvent(IDomainEvent domainEvent) =>
        _domainEvents.Add(domainEvent);

    public bool Equals(Entity<TId>? other)
    {
        if (other is null) return false;
        if (other.GetType() != GetType()) return false;
        return EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    public override bool Equals(object? obj) => Equals(obj as Entity<TId>);
    public override int GetHashCode() => Id.GetHashCode();
    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) =>
        left?.Equals(right) ?? right is null;
    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) =>
        !(left == right);
}
```

**`Primitives/IDomainEvent.cs`**
```csharp
using MediatR;
namespace Gulafshon.Identity.Domain.Primitives;

public interface IDomainEvent : INotification;
```

**`Primitives/Result.cs`** — Full railway-oriented Result pattern:
```csharp
namespace Gulafshon.Identity.Domain.Primitives;

public class Result
{
    protected Result(bool isSuccess, Error error)
    {
        if (isSuccess && error != Error.None)
            throw new InvalidOperationException("Success result cannot have an error.");
        if (!isSuccess && error == Error.None)
            throw new InvalidOperationException("Failure result must have an error.");

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }

    public static Result Success() => new(true, Error.None);
    public static Result Failure(Error error) => new(false, error);
    public static Result<TValue> Success<TValue>(TValue value) =>
        new(value, true, Error.None);
    public static Result<TValue> Failure<TValue>(Error error) =>
        new(default, false, error);
}

public sealed class Result<TValue> : Result
{
    private readonly TValue? _value;

    internal Result(TValue? value, bool isSuccess, Error error)
        : base(isSuccess, error) => _value = value;

    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access value of a failed result.");
}
```

**`Primitives/Error.cs`**
```csharp
namespace Gulafshon.Identity.Domain.Primitives;

public sealed record Error(string Code, string Description)
{
    public static readonly Error None = new(string.Empty, string.Empty);

    public static Error NotFound(string code, string description) =>
        new($"NotFound.{code}", description);

    public static Error Validation(string code, string description) =>
        new($"Validation.{code}", description);

    public static Error Conflict(string code, string description) =>
        new($"Conflict.{code}", description);

    public static Error Unauthorized(string code, string description) =>
        new($"Unauthorized.{code}", description);
}
```

### Entities

**`Entities/ApplicationUser.cs`**
```csharp
using Gulafshon.Identity.Domain.Events;
using Gulafshon.Identity.Domain.Primitives;
using Microsoft.AspNetCore.Identity;

namespace Gulafshon.Identity.Domain.Entities;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    private readonly List<IDomainEvent> _domainEvents = [];

    private ApplicationUser() { } // EF Core

    public string FullName { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public DateTime? LastLoginAtUtc { get; private set; }
    public bool IsActive { get; private set; }

    // Stored hashed
    public string? RefreshTokenHash { get; private set; }
    public DateTime? RefreshTokenExpiryUtc { get; private set; }

    public IReadOnlyList<IDomainEvent> GetDomainEvents() => _domainEvents.AsReadOnly();
    public void ClearDomainEvents() => _domainEvents.Clear();

    public static ApplicationUser Create(string email, string fullName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email.ToLowerInvariant(),
            UserName = email.ToLowerInvariant(),
            NormalizedEmail = email.ToUpperInvariant(),
            NormalizedUserName = email.ToUpperInvariant(),
            FullName = fullName.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
        };

        user._domainEvents.Add(new UserRegisteredDomainEvent(user.Id, email));
        return user;
    }

    public void SetRefreshToken(string tokenHash, DateTime expiryUtc)
    {
        RefreshTokenHash = tokenHash;
        RefreshTokenExpiryUtc = expiryUtc;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RecordLogin()
    {
        LastLoginAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
        _domainEvents.Add(new UserLoggedInDomainEvent(Id));
    }

    public void RevokeRefreshToken()
    {
        RefreshTokenHash = null;
        RefreshTokenExpiryUtc = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public bool IsRefreshTokenValid(string tokenHash) =>
        RefreshTokenHash == tokenHash &&
        RefreshTokenExpiryUtc.HasValue &&
        RefreshTokenExpiryUtc.Value > DateTime.UtcNow;
}
```

### Events

**`Events/UserRegisteredDomainEvent.cs`**
```csharp
using Gulafshon.Identity.Domain.Primitives;
namespace Gulafshon.Identity.Domain.Events;

public sealed record UserRegisteredDomainEvent(
    Guid UserId,
    string Email) : IDomainEvent;
```

**`Events/UserLoggedInDomainEvent.cs`**
```csharp
using Gulafshon.Identity.Domain.Primitives;
namespace Gulafshon.Identity.Domain.Events;

public sealed record UserLoggedInDomainEvent(Guid UserId) : IDomainEvent;
```

### Errors

**`Errors/DomainErrors.cs`**
```csharp
using Gulafshon.Identity.Domain.Primitives;
namespace Gulafshon.Identity.Domain.Errors;

public static class DomainErrors
{
    public static class User
    {
        public static readonly Error NotFound =
            Error.NotFound("User.NotFound", "Foydalanuvchi topilmadi.");

        public static readonly Error InvalidCredentials =
            Error.Unauthorized("User.InvalidCredentials", "Email yoki parol noto'g'ri.");

        public static readonly Error EmailAlreadyExists =
            Error.Conflict("User.EmailAlreadyExists", "Bu email allaqachon ro'yxatdan o'tgan.");

        public static readonly Error AccountDeactivated =
            Error.Unauthorized("User.AccountDeactivated", "Hisobingiz o'chirilgan.");

        public static readonly Error InvalidRefreshToken =
            Error.Unauthorized("User.InvalidRefreshToken", "Refresh token yaroqsiz yoki muddati o'tgan.");

        public static readonly Error EmailNotConfirmed =
            Error.Unauthorized("User.EmailNotConfirmed", "Email tasdiqlanmagan. Pochtangizni tekshiring.");
    }

    public static class Token
    {
        public static readonly Error InvalidAccessToken =
            Error.Unauthorized("Token.Invalid", "Access token yaroqsiz.");
    }
}
```

---

## Step 4 — Application Layer

### Abstractions (interfaces that Infrastructure must implement)

**`Common/Interfaces/IJwtTokenGenerator.cs`**
```csharp
using Gulafshon.Identity.Domain.Entities;
namespace Gulafshon.Identity.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateAccessToken(ApplicationUser user, IList<string> roles);
    string GenerateRefreshToken();
    Guid? GetUserIdFromExpiredToken(string token);
}
```

**`Common/Interfaces/IEmailService.cs`**
```csharp
namespace Gulafshon.Identity.Application.Common.Interfaces;

public interface IEmailService
{
    Task SendEmailConfirmationAsync(
        string toEmail,
        string fullName,
        string confirmationLink,
        CancellationToken cancellationToken = default);

    Task SendPasswordResetAsync(
        string toEmail,
        string fullName,
        string resetLink,
        CancellationToken cancellationToken = default);
}
```

**`Common/Interfaces/ICurrentUserService.cs`**
```csharp
namespace Gulafshon.Identity.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
}
```

**`Common/Interfaces/IDateTimeProvider.cs`**
```csharp
namespace Gulafshon.Identity.Application.Common.Interfaces;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
```

**`Common/Interfaces/IRefreshTokenCache.cs`**
```csharp
namespace Gulafshon.Identity.Application.Common.Interfaces;

public interface IRefreshTokenCache
{
    Task BlacklistAccessTokenAsync(string jti, TimeSpan expiry, CancellationToken ct = default);
    Task<bool> IsAccessTokenBlacklistedAsync(string jti, CancellationToken ct = default);
}
```

### MediatR Pipeline Behaviors

**`Behaviors/ValidationBehavior.cs`**
```csharp
using FluentValidation;
using Gulafshon.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshon.Identity.Application.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next(cancellationToken);

        var context = new ValidationContext<TRequest>(request);

        var validationResults = await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count == 0)
            return await next(cancellationToken);

        var errorMessage = string.Join("; ", failures.Select(f => f.ErrorMessage));
        var error = Error.Validation("Validation.Failed", errorMessage);

        // Result<T> or Result — construct via reflection-safe factory
        return CreateFailureResult<TResponse>(error);
    }

    private static TResponse CreateFailureResult<T>(Error error)
    {
        var type = typeof(T);

        if (type == typeof(Result))
            return (TResponse)(object)Result.Failure(error);

        var valueType = type.GetGenericArguments()[0];
        var method = typeof(Result)
            .GetMethod(nameof(Result.Failure), 1, [typeof(Error)])!
            .MakeGenericMethod(valueType);

        return (TResponse)method.Invoke(null, [error])!;
    }
}
```

**`Behaviors/LoggingBehavior.cs`**
```csharp
using MediatR;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Gulafshon.Identity.Application.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation("Handling {RequestName}", requestName);

        try
        {
            var response = await next(cancellationToken);
            stopwatch.Stop();
            logger.LogInformation(
                "Handled {RequestName} in {ElapsedMs}ms",
                requestName,
                stopwatch.ElapsedMilliseconds);
            return response;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            logger.LogError(
                ex,
                "Error handling {RequestName} after {ElapsedMs}ms",
                requestName,
                stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}
```

### Features — Vertical Slices

Each feature below follows the exact same pattern. Create ALL of these:

---

#### `Features/Auth/Commands/Register/`

**`RegisterCommand.cs`**
```csharp
using Gulafshon.Identity.Domain.Primitives;
using MediatR;
namespace Gulafshon.Identity.Application.Features.Auth.Commands.Register;

public sealed record RegisterCommand(
    string FullName,
    string Email,
    string Password,
    string ConfirmPassword) : IRequest<Result<RegisterResponse>>;

public sealed record RegisterResponse(Guid UserId, string Email);
```

**`RegisterCommandValidator.cs`**
```csharp
using FluentValidation;
namespace Gulafshon.Identity.Application.Features.Auth.Commands.Register;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Ism-familiya kiritilishi shart.")
            .MaximumLength(100).WithMessage("Ism-familiya 100 belgidan oshmasligi kerak.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email kiritilishi shart.")
            .EmailAddress().WithMessage("Email formati noto'g'ri.")
            .MaximumLength(256);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Parol kiritilishi shart.")
            .MinimumLength(8).WithMessage("Parol kamida 8 belgidan iborat bo'lishi kerak.")
            .Matches("[A-Z]").WithMessage("Parolda kamida bitta katta harf bo'lishi kerak.")
            .Matches("[0-9]").WithMessage("Parolda kamida bitta raqam bo'lishi kerak.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage("Parollar mos kelmadi.");
    }
}
```

**`RegisterCommandHandler.cs`**
```csharp
using Gulafshon.Identity.Domain.Entities;
using Gulafshon.Identity.Domain.Errors;
using Gulafshon.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshon.Identity.Application.Features.Auth.Commands.Register;

internal sealed class RegisterCommandHandler(
    UserManager<ApplicationUser> userManager) 
    : IRequestHandler<RegisterCommand, Result<RegisterResponse>>
{
    public async Task<Result<RegisterResponse>> Handle(
        RegisterCommand request,
        CancellationToken cancellationToken)
    {
        var existingUser = await userManager.FindByEmailAsync(request.Email);
        if (existingUser is not null)
            return Result.Failure<RegisterResponse>(DomainErrors.User.EmailAlreadyExists);

        var user = ApplicationUser.Create(request.Email, request.FullName);

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errorDescription = createResult.Errors.First().Description;
            return Result.Failure<RegisterResponse>(
                Error.Validation("Identity.CreateFailed", errorDescription));
        }

        await userManager.AddToRoleAsync(user, "Customer");

        // TODO: dispatch email confirmation via domain event handler
        // (UserRegisteredDomainEvent → send confirmation email)

        return Result.Success(new RegisterResponse(user.Id, user.Email!));
    }
}
```

---

#### `Features/Auth/Commands/Login/`

**`LoginCommand.cs`**
```csharp
using Gulafshon.Identity.Domain.Primitives;
using MediatR;
namespace Gulafshon.Identity.Application.Features.Auth.Commands.Login;

public sealed record LoginCommand(
    string Email,
    string Password) : IRequest<Result<LoginResponse>>;

public sealed record LoginResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAtUtc);
```

**`LoginCommandValidator.cs`**
```csharp
using FluentValidation;
namespace Gulafshon.Identity.Application.Features.Auth.Commands.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().EmailAddress();

        RuleFor(x => x.Password)
            .NotEmpty();
    }
}
```

**`LoginCommandHandler.cs`**
```csharp
using Gulafshon.Identity.Application.Common.Interfaces;
using Gulafshon.Identity.Domain.Entities;
using Gulafshon.Identity.Domain.Errors;
using Gulafshon.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshon.Identity.Application.Features.Auth.Commands.Login;

internal sealed class LoginCommandHandler(
    UserManager<ApplicationUser> userManager,
    IJwtTokenGenerator jwtTokenGenerator,
    IDateTimeProvider dateTimeProvider)
    : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    public async Task<Result<LoginResponse>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Result.Failure<LoginResponse>(DomainErrors.User.InvalidCredentials);

        if (!user.IsActive)
            return Result.Failure<LoginResponse>(DomainErrors.User.AccountDeactivated);

        var isPasswordValid = await userManager.CheckPasswordAsync(user, request.Password);
        if (!isPasswordValid)
            return Result.Failure<LoginResponse>(DomainErrors.User.InvalidCredentials);

        var roles = await userManager.GetRolesAsync(user);
        var accessToken = jwtTokenGenerator.GenerateAccessToken(user, roles);
        var rawRefreshToken = jwtTokenGenerator.GenerateRefreshToken();

        // Hash refresh token before storing
        var refreshTokenHash = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(rawRefreshToken)));

        var expiryUtc = dateTimeProvider.UtcNow.AddDays(7);
        user.SetRefreshToken(refreshTokenHash, expiryUtc);
        user.RecordLogin();

        await userManager.UpdateAsync(user);

        return Result.Success(new LoginResponse(
            accessToken,
            rawRefreshToken,
            dateTimeProvider.UtcNow.AddMinutes(15)));
    }
}
```

---

#### `Features/Auth/Commands/RefreshToken/`

Create `RefreshTokenCommand.cs`, `RefreshTokenCommandValidator.cs`, `RefreshTokenCommandHandler.cs` following the exact same pattern. Handler logic: validate incoming raw refresh token by hashing it and comparing with stored hash, check expiry, generate new token pair, update user.

---

#### `Features/Auth/Commands/Logout/`

Create `LogoutCommand.cs` and `LogoutCommandHandler.cs`. Handler: call `user.RevokeRefreshToken()`, blacklist the current access token JTI in Redis via `IRefreshTokenCache`, update user.

---

#### `Features/Auth/Commands/ForgotPassword/`

Create command, validator, handler. Handler: find user by email, generate reset token via `userManager.GeneratePasswordResetTokenAsync`, dispatch `IEmailService.SendPasswordResetAsync`. Always return `Result.Success()` even if user not found (security — don't reveal existence).

---

#### `Features/Auth/Commands/ResetPassword/`

Create command (`Token`, `Email`, `NewPassword`, `ConfirmPassword`), validator, handler. Handler: find user, call `userManager.ResetPasswordAsync`.

---

#### `Features/Auth/Commands/ConfirmEmail/`

Create command (`UserId`, `Token`), handler. Handler: find user by id, call `userManager.ConfirmEmailAsync`.

---

#### `Features/Users/Queries/GetCurrentUser/`

**`GetCurrentUserQuery.cs`**
```csharp
using Gulafshon.Identity.Domain.Primitives;
using MediatR;
namespace Gulafshon.Identity.Application.Features.Users.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery : IRequest<Result<CurrentUserResponse>>;

public sealed record CurrentUserResponse(
    Guid Id,
    string FullName,
    string Email,
    IList<string> Roles,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc);
```

**`GetCurrentUserQueryHandler.cs`** — inject `ICurrentUserService`, `UserManager`. Find user by `ICurrentUserService.UserId`. Return mapped response.

---

### `DependencyInjection.cs`
```csharp
using FluentValidation;
using Gulafshon.Identity.Application.Behaviors;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Gulafshon.Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}
```

---

## Step 5 — Infrastructure Layer

### Settings Records

**`Settings/JwtSettings.cs`**
```csharp
namespace Gulafshon.Identity.Infrastructure.Settings;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Secret { get; init; } = string.Empty;
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public int AccessTokenExpiryMinutes { get; init; } = 15;
    public int RefreshTokenExpiryDays { get; init; } = 7;
}
```

### JWT Token Generator

**`Authentication/JwtTokenGenerator.cs`**
```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Gulafshon.Identity.Application.Common.Interfaces;
using Gulafshon.Identity.Domain.Entities;
using Gulafshon.Identity.Infrastructure.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Gulafshon.Identity.Infrastructure.Authentication;

internal sealed class JwtTokenGenerator(
    IOptions<JwtSettings> options,
    IDateTimeProvider dateTimeProvider) : IJwtTokenGenerator
{
    private readonly JwtSettings _settings = options.Value;

    // Cache the signing key — don't recreate on every call
    private readonly SymmetricSecurityKey _signingKey =
        new(Encoding.UTF8.GetBytes(options.Value.Secret));

    public string GenerateAccessToken(ApplicationUser user, IList<string> roles)
    {
        var claims = BuildClaims(user, roles);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = dateTimeProvider.UtcNow.AddMinutes(_settings.AccessTokenExpiryMinutes),
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            SigningCredentials = new SigningCredentials(
                _signingKey,
                SecurityAlgorithms.HmacSha256Signature)
        };

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateToken(tokenDescriptor);
        return handler.WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(randomBytes);
    }

    public Guid? GetUserIdFromExpiredToken(string token)
    {
        var validationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = _signingKey,
            ValidateLifetime = false // We intentionally allow expired tokens here
        };

        var handler = new JwtSecurityTokenHandler();

        try
        {
            var principal = handler.ValidateToken(token, validationParameters, out _);
            var userId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return Guid.TryParse(userId, out var guid) ? guid : null;
        }
        catch
        {
            return null;
        }
    }

    private static List<Claim> BuildClaims(ApplicationUser user, IList<string> roles)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email!),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64),
            new("fullName", user.FullName),
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        return claims;
    }
}
```

### Persistence

**`Persistence/ApplicationDbContext.cs`**
```csharp
using Gulafshon.Identity.Domain.Entities;
using Gulafshon.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Gulafshon.Identity.Infrastructure.Persistence;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    IPublisher publisher)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Rename default Identity tables
        builder.Entity<ApplicationUser>().ToTable("users");
        builder.Entity<ApplicationRole>().ToTable("roles");
        builder.HasDefaultSchema("identity");
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var result = await base.SaveChangesAsync(cancellationToken);
        await DispatchDomainEventsAsync(cancellationToken);
        return result;
    }

    private async Task DispatchDomainEventsAsync(CancellationToken cancellationToken)
    {
        var domainEntities = ChangeTracker
            .Entries<ApplicationUser>()
            .Where(e => e.Entity.GetDomainEvents().Count != 0)
            .ToList();

        var domainEvents = domainEntities
            .SelectMany(e => e.Entity.GetDomainEvents())
            .ToList();

        domainEntities.ForEach(e => e.Entity.ClearDomainEvents());

        foreach (var domainEvent in domainEvents)
            await publisher.Publish(domainEvent, cancellationToken);
    }
}
```

**`Persistence/ApplicationRole.cs`**
```csharp
using Microsoft.AspNetCore.Identity;
namespace Gulafshon.Identity.Infrastructure.Persistence;
public sealed class ApplicationRole : IdentityRole<Guid>;
```

**`Persistence/Configurations/UserConfiguration.cs`** — `IEntityTypeConfiguration<ApplicationUser>` with proper indexes on `email`, `refresh_token_hash`, `created_at_utc`.

**`Persistence/Seeders/RoleSeeder.cs`** — Seeds `Customer`, `Seller`, `Admin` roles on startup.

### Services

**`Services/CurrentUserService.cs`** — implements `ICurrentUserService`, inject `IHttpContextAccessor`, read claims from `HttpContext.User`.

**`Services/DateTimeProvider.cs`** — implements `IDateTimeProvider`, returns `DateTime.UtcNow`.

**`Services/EmailService.cs`** — stub implementation of `IEmailService` (logs to Serilog for now). Later replace with real SMTP/SendGrid.

**`Services/RefreshTokenCache.cs`** — implements `IRefreshTokenCache` using `IConnectionMultiplexer` (Redis). Blacklist key: `"blacklisted_jti:{jti}"`.

### `DependencyInjection.cs`
```csharp
using Gulafshon.Identity.Application.Common.Interfaces;
using Gulafshon.Identity.Infrastructure.Authentication;
using Gulafshon.Identity.Infrastructure.Persistence;
using Gulafshon.Identity.Infrastructure.Services;
using Gulafshon.Identity.Infrastructure.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using System.Text;

namespace Gulafshon.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddPersistence(configuration)
            .AddIdentityCore()
            .AddJwtAuthentication(configuration)
            .AddRedisCache(configuration)
            .AddServices();

        return services;
    }

    private static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__ef_migrations_history", "identity");
                    npgsql.EnableRetryOnFailure(maxRetryCount: 3);
                }));

        return services;
    }

    private static IServiceCollection AddIdentityCore(
        this IServiceCollection services)
    {
        services
            .AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;

                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false; // Set true in production

                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        return services;
    }

    private static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSettings = configuration
            .GetSection(JwtSettings.SectionName)
            .Get<JwtSettings>()!;

        services.Configure<JwtSettings>(
            configuration.GetSection(JwtSettings.SectionName));

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings.Secret)),
                    ClockSkew = TimeSpan.Zero // No tolerance — tokens expire exactly on time
                };
            });

        services.AddAuthorization();

        return services;
    }

    private static IServiceCollection AddRedisCache(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConnection = configuration.GetConnectionString("Redis")!;
        services.AddSingleton<IConnectionMultiplexer>(
            ConnectionMultiplexer.Connect(redisConnection));

        return services;
    }

    private static IServiceCollection AddServices(
        this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IRefreshTokenCache, RefreshTokenCache>();

        return services;
    }
}
```

---

## Step 6 — API Layer

### Minimal API Endpoint Pattern (no controllers)

**`Common/IEndpoint.cs`**
```csharp
namespace Gulafshon.Identity.API.Common;
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
```

**`Endpoints/Auth/RegisterEndpoint.cs`**
```csharp
using Gulafshon.Identity.API.Common;
using Gulafshon.Identity.Application.Features.Auth.Commands.Register;
using Gulafshon.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshon.Identity.API.Endpoints.Auth;

internal sealed class RegisterEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/auth/register", async (
            RegisterCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/v1/users/{result.Value.UserId}", result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("Register")
        .WithTags("Auth")
        .WithSummary("Yangi foydalanuvchi ro'yxatdan o'tkazish")
        .AllowAnonymous()
        .Produces<RegisterResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
```

Create the same pattern for: `LoginEndpoint`, `RefreshTokenEndpoint`, `LogoutEndpoint`, `ForgotPasswordEndpoint`, `ResetPasswordEndpoint`, `ConfirmEmailEndpoint`, `GetCurrentUserEndpoint`.

**`Extensions/ErrorExtensions.cs`** — extension method `ToProblemDetails()` on `Error` that maps error code prefixes to HTTP status codes:
- `NotFound.*` → 404
- `Validation.*` → 400
- `Conflict.*` → 409
- `Unauthorized.*` → 401
- default → 500

### Middleware

**`Middleware/ExceptionHandlingMiddleware.cs`** — catches unhandled exceptions, logs with Serilog, returns `ProblemDetails` with 500. Never expose exception details in production.

### `Program.cs`
```csharp
using Gulafshon.Identity.API.Extensions;
using Gulafshon.Identity.Application;
using Gulafshon.Identity.Infrastructure;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, cfg) =>
        cfg.ReadFrom.Configuration(ctx.Configuration));

    builder.Services
        .AddApplicationServices()
        .AddInfrastructureServices(builder.Configuration)
        .AddApiServices();

    builder.Services.AddOpenApi();

    var app = builder.Build();

    await app.ApplyMigrationsAsync();
    await app.SeedRolesAsync();

    app.UseMiddleware<ExceptionHandlingMiddleware>();
    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

    if (app.Environment.IsDevelopment())
        app.MapOpenApi();

    app.MapRegisteredEndpoints(); // scans and registers all IEndpoint implementations

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
```

---

## Step 7 — Configuration Files

**`appsettings.json`**
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.EntityFrameworkCore": "Warning"
      }
    },
    "WriteTo": [
      { "Name": "Console" },
      {
        "Name": "File",
        "Args": {
          "path": "logs/identity-.log",
          "rollingInterval": "Day"
        }
      }
    ]
  },
  "Jwt": {
    "Issuer": "Gulafshon.Identity",
    "Audience": "Gulafshon.Client",
    "AccessTokenExpiryMinutes": 15,
    "RefreshTokenExpiryDays": 7
  },
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=gulafshon_identity;Username=postgres;Password=your_password",
    "Redis": "localhost:6379"
  }
}
```

**`appsettings.Development.json`** — override with development values. JWT Secret goes here (use `dotnet user-secrets` in production pipeline).

---

## Step 8 — Database Migration

After all code is in place:

```bash
cd src/Gulafshon.Identity.API

dotnet ef migrations add InitialCreate \
  --project ../Gulafshon.Identity.Infrastructure \
  --startup-project . \
  --output-dir Persistence/Migrations

dotnet ef database update \
  --project ../Gulafshon.Identity.Infrastructure \
  --startup-project .
```

---

## Step 9 — Tests

### Architecture Tests

**`LayerDependencyTests.cs`**
```csharp
using NetArchTest.Rules;
using FluentAssertions;

public class LayerDependencyTests
{
    private const string DomainNamespace = "Gulafshon.Identity.Domain";
    private const string ApplicationNamespace = "Gulafshon.Identity.Application";
    private const string InfrastructureNamespace = "Gulafshon.Identity.Infrastructure";
    private const string ApiNamespace = "Gulafshon.Identity.API";

    [Fact]
    public void Domain_Should_Not_HaveDependencyOn_Application()
    {
        var result = Types.InAssembly(typeof(Domain.Primitives.Result).Assembly)
            .ShouldNot().HaveDependencyOn(ApplicationNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Domain_Should_Not_HaveDependencyOn_Infrastructure()
    {
        var result = Types.InAssembly(typeof(Domain.Primitives.Result).Assembly)
            .ShouldNot().HaveDependencyOn(InfrastructureNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Application_Should_Not_HaveDependencyOn_Infrastructure()
    {
        var result = Types.InAssembly(typeof(Application.DependencyInjection).Assembly)
            .ShouldNot().HaveDependencyOn(InfrastructureNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Handlers_Should_Be_InternalAndSealed()
    {
        var result = Types.InAssembly(typeof(Application.DependencyInjection).Assembly)
            .That().HaveNameEndingWith("Handler")
            .Should().BeSealed()
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }
}
```

### Unit Tests

**`Features/Auth/LoginCommandHandlerTests.cs`** — test happy path, invalid credentials, deactivated account. Use NSubstitute to mock `UserManager`, `IJwtTokenGenerator`, `IDateTimeProvider`.

### Integration Tests

**`Auth/AuthEndpointsIntegrationTests.cs`** — use `WebApplicationFactory` + Testcontainers PostgreSQL. Test full register → login → refresh → logout flow.

---

## Step 10 — Docker Support

**`docker-compose.yml`** in solution root:
```yaml
version: '3.9'
services:
  postgres:
    image: postgres:16-alpine
    environment:
      POSTGRES_DB: gulafshon_identity
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"

volumes:
  postgres_data:
```

---

## Final Checklist

After completing all steps, verify:

- [ ] `dotnet build` passes with zero warnings
- [ ] `dotnet test` — all architecture tests pass (layer boundaries enforced)
- [ ] `dotnet test` — all unit tests pass
- [ ] Register → Login → RefreshToken → Logout full flow works end-to-end
- [ ] Invalid login returns 401 (not 500)
- [ ] Validation errors return 400 with field-level messages
- [ ] All handlers are `internal sealed`
- [ ] No `new` on dependencies inside handlers
- [ ] No raw SQL or EF references in Domain or Application layers
- [ ] Serilog structured logs appear on startup
- [ ] JWT tokens have correct `iss`, `aud`, `exp`, `sub` claims
- [ ] Refresh tokens are stored as SHA-256 hash, never plaintext

---

## Important Notes for Claude Code

1. Build projects in order: Domain → Application → Infrastructure → API → Tests
2. After each project, run `dotnet build` on that project before proceeding
3. If a NuGet package is not found, check the version and try without pinning the version
4. The `ValidationBehavior` generic constraint requires `TResponse : Result` — this is intentional
5. For `UserManager<ApplicationUser>` in Application layer — this is acceptable because `Microsoft.AspNetCore.Identity.Core` is a pure abstraction package with no EF dependency
6. Apply migrations only after Infrastructure and API are both buildable
7. Never hardcode the JWT secret — use `dotnet user-secrets set "Jwt:Secret" "your-32-char-minimum-secret"` for local dev
