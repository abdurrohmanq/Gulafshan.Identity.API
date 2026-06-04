# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Build entire solution
dotnet build

# Run the API (requires Docker services running first)
docker-compose up -d          # start PostgreSQL + Redis
dotnet run --project Gulafshan.Identity.API/

# Run all tests
dotnet test

# Run a single test project
dotnet test tests/Gulafshan.Identity.UnitTests/
dotnet test tests/Gulafshan.Identity.ArchitectureTests/

# Run a single test by name
dotnet test --filter "FullyQualifiedName~LoginCommandHandlerTests"

# EF Core migrations (run from solution root)
dotnet ef migrations add <MigrationName> \
  --project src/Gulafshan.Identity.Infrastructure \
  --startup-project Gulafshan.Identity.API

dotnet ef database update \
  --project src/Gulafshan.Identity.Infrastructure \
  --startup-project Gulafshan.Identity.API

# JWT secret (never commit — use user-secrets for local dev)
dotnet user-secrets set "Jwt:Secret" "your-32-char-minimum-secret" --project Gulafshan.Identity.API/
```

## Architecture

**Vertical Slice + Clean Architecture hybrid.** Strict layer direction: `API → Application → Domain ← Infrastructure`.

```
src/
  Gulafshan.Identity.Domain/          # Zero EF/MediatR deps (only MediatR.Contracts for IDomainEvent)
    Primitives/                       # Result<T>, Error, Entity<T>, IDomainEvent
    Entities/ApplicationUser.cs       # Factory method Create(), domain methods only
    Events/                           # UserRegisteredDomainEvent, UserLoggedInDomainEvent
    Errors/DomainErrors.cs            # All static error codes

  Gulafshan.Identity.Application/     # CQRS slices, no EF references
    Features/Auth/Commands/{Action}/  # Command + Validator + Handler per folder
    Features/Users/Queries/{Action}/
    Common/Interfaces/                # IJwtTokenGenerator, IEmailService, ICurrentUserService,
                                      # IDateTimeProvider, IRefreshTokenCache
    Behaviors/                        # LoggingBehavior, ValidationBehavior (MediatR pipeline)
    DependencyInjection.cs

  Gulafshan.Identity.Infrastructure/  # Implements Application interfaces
    Persistence/ApplicationDbContext.cs  # IdentityDbContext, dispatches domain events in SaveChangesAsync
    Persistence/Configurations/         # EF entity configs
    Persistence/Seeders/RoleSeeder.cs   # Seeds Customer/Seller/Admin roles on startup
    Authentication/JwtTokenGenerator.cs # Cached signing key, SHA-256 refresh token hashing
    Services/                           # CurrentUserService, DateTimeProvider, EmailService(stub), RefreshTokenCache(Redis)
    Settings/JwtSettings.cs
    DependencyInjection.cs

Gulafshan.Identity.API/               # Minimal API endpoints, no controllers
  Endpoints/Auth/                     # RegisterEndpoint, LoginEndpoint, RefreshTokenEndpoint,
                                      # LogoutEndpoint, ForgotPasswordEndpoint, ResetPasswordEndpoint,
                                      # ConfirmEmailEndpoint
  Endpoints/Users/GetCurrentUserEndpoint.cs
  Common/IEndpoint.cs                 # Endpoint interface, auto-scanned on startup
  Extensions/ErrorExtensions.cs      # Error → ProblemDetails HTTP mapping
  Extensions/ApiServiceExtensions.cs # Rate limiting, endpoint scanning, migration runner
  Middleware/ExceptionHandlingMiddleware.cs
  Program.cs

tests/
  Gulafshan.Identity.UnitTests/       # Handlers tested with NSubstitute mocks + Bogus fakes
  Gulafshan.Identity.IntegrationTests/ # WebApplicationFactory + real endpoints
  Gulafshan.Identity.ArchitectureTests/ # NetArchTest layer boundary enforcement
```

## Key Design Decisions

**Result pattern** — All business operations return `Result` or `Result<T>`. Never throw for business failures. `ValidationBehavior` converts FluentValidation errors into `Result.Failure` before the handler runs.

**Refresh token security** — Raw refresh tokens are never stored. Only the SHA-256 hex hash is stored in `ApplicationUser.RefreshTokenHash`. Redis blacklists access token JTIs on logout.

**Domain event dispatch** — `ApplicationDbContext.SaveChangesAsync` collects domain events from `ApplicationUser`, saves to DB, then publishes via MediatR `IPublisher`. Order: persist first, then dispatch.

**Endpoint registration** — All `IEndpoint` implementations are auto-scanned from the API assembly at startup via `AddApiServices()` / `MapRegisteredEndpoints()`.

**JWT** — `ClockSkew = TimeSpan.Zero` (exact expiry), signing key cached in `JwtTokenGenerator` (not recreated per request).

**Rate limiting** — `auth` policy: 10 requests/minute per IP on all auth endpoints.

## Infrastructure Requirements

- PostgreSQL 16 (schema: `identity`, migration history: `identity.__ef_migrations_history`)
- Redis 7 (refresh token JTI blacklisting)
- `docker-compose up -d` starts both locally

## Architecture Rules (from CLAUDE.md in Gulafshan.Identity.API/)

- All handlers must be `internal sealed`
- All commands/queries/responses must be `sealed record`
- Domain layer must not reference Application, Infrastructure, or API
- Application layer must not reference Infrastructure
- No raw SQL or EF references in Domain or Application
- Never return `null` from `Result<T>` methods — always `Result.Failure(...)`
- Refresh tokens must be hashed before storing
