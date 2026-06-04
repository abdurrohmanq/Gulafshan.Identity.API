# CLAUDE.md — Gulafshon.Identity Development Rules

## Core Principles (Non-negotiable)

### SOLID
- **S** — Every class has ONE reason to change. One responsibility, one job.
- **O** — Open for extension, closed for modification. Use abstractions, not concrete classes.
- **L** — Implementations must be substitutable for their abstractions without breaking behavior.
- **I** — Small, focused interfaces. Never force a class to implement methods it doesn't need.
- **D** — Depend on abstractions, never on concretions. Infrastructure implements, Domain defines.

### DRY
- Zero tolerance for duplicated logic. Extract to shared kernel or base class.
- Same validation logic must exist in exactly ONE place (FluentValidation validators).
- Reuse `Result<T>` everywhere. Never throw exceptions for business logic failures.

### KISS
- If a method needs a comment to explain what it does, rename it or split it.
- No clever one-liners that obscure intent. Readability > brevity.
- Prefer explicit over implicit. No magic strings anywhere.

### YAGNI
- Do not build what is not needed today. No speculative abstractions.
- No `IUserServiceV2` "just in case". Refactor when the need arises.
- No unused parameters, unused properties, unused using statements.

---

## Architecture Rules

### Layer Dependency Direction (STRICT)
```
API → Application → Domain ← Infrastructure
```
- Domain knows NOTHING about Application, Infrastructure, or API.
- Application knows Domain only. Never references Infrastructure directly.
- Infrastructure implements interfaces defined in Application or Domain.
- API references Application (dispatches commands/queries via MediatR). Never calls Infrastructure directly.

### Vertical Slice Rules
- Each feature lives in its own folder: `Features/{Feature}/Commands/{Action}/` or `Features/{Feature}/Queries/{Action}/`
- Each slice contains: Command/Query record, Handler, Validator, Response record — all in one folder.
- Handlers are `internal sealed class`. Never public.
- Commands and Queries are `sealed record`. Immutable by design.

### CQRS Rules
- Commands: mutate state, return `Result` or `Result<T>`. Never return raw data.
- Queries: read-only, return `Result<T>`. Never mutate state.
- Use MediatR for all dispatch. Controllers/Endpoints only call `_mediator.Send(...)`.

---

## Code Style Rules

### Naming
- Interfaces: `IEmailService`, `IJwtTokenGenerator` — always `I` prefix.
- Handlers: `LoginCommandHandler`, `RegisterCommandHandler` — always `{Action}{Type}Handler`.
- Validators: `LoginCommandValidator` — always `{Command}Validator`.
- Errors: `DomainErrors.User.NotFound` — always static readonly, never hardcoded strings.
- Private fields: `_camelCase` with underscore prefix.
- No abbreviations. `usr` → `user`, `req` → `request`, `res` → `response`.

### Methods
- Max 20 lines per method. If longer, extract.
- Max 3 parameters. If more, use a record/object.
- Guard clauses at top (fail fast). No deeply nested if-else.
- Always use `cancellationToken` in async methods.

### Classes
- `sealed` by default unless designed for inheritance.
- `internal` by default unless it must cross assembly boundaries.
- No static mutable state. No singletons with mutable state.
- Constructor injection only. Never `new` a dependency inside a class.

### Records
- All Commands, Queries, Responses, DTOs, Errors, ValueObjects → `sealed record`.
- Immutable by default. No `set` properties on domain objects — only `private set` or `init`.

---

## Security Rules
- Never log passwords, tokens, or PII.
- Never return stack traces to clients. Use ProblemDetails RFC 7807.
- Always hash passwords via ASP.NET Core Identity (never custom hashing).
- JWT secrets must come from configuration, never hardcoded.
- Refresh tokens must be hashed before storing in DB.
- Rate limiting on all auth endpoints (login, register, forgot-password).
- Use `CancellationToken` everywhere to prevent resource leaks.

---

## Error Handling Rules
- Business logic failures → `Result.Failure(DomainErrors.X.Y)`. Never throw.
- Infrastructure failures (DB down, external service) → let exceptions propagate to middleware.
- One global `ExceptionHandlingMiddleware` converts unhandled exceptions to ProblemDetails.
- `ValidationBehavior` (MediatR pipeline) converts FluentValidation errors to `Result.Failure`.
- Never use `try-catch` inside handlers for business logic. Only in infrastructure for external calls.

---

## Performance Rules
- Always use `AsNoTracking()` for read-only queries.
- Index all FK columns and frequently filtered columns.
- Use `IAsyncEnumerable` for streaming large datasets.
- Cache JWT signing key — don't re-parse on every request.
- Use `ConfigureAwait(false)` in library/infrastructure code.

---

## Testing Rules
- Unit test: Domain entities and Application handlers (no DB, mock everything).
- Integration test: Infrastructure + DB with Testcontainers (PostgreSQL).
- Architecture test: NetArchTest validates layer boundaries don't break.
- Naming: `MethodName_StateUnderTest_ExpectedBehavior`.
- Each test: Arrange / Act / Assert — always these three sections, always in order.

---

## What Claude Must NEVER Do
- Never put business logic in Controllers or Endpoints.
- Never put database queries in Domain layer.
- Never reference `Microsoft.EntityFrameworkCore` in Domain or Application projects.
- Never use `dynamic` or `object` type for return values.
- Never suppress nullable warnings with `!` without a comment explaining why.
- Never commit connection strings or secrets (use `appsettings.Development.json` + user-secrets).
- Never return `null` from a method that returns `Result<T>` — always return `Result.Failure(...)`.